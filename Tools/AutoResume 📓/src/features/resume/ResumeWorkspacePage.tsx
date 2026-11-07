import { useEffect, useMemo, useRef, useState } from 'react';
import type { ChangeEvent } from 'react';
import BackupControls from '../backup/BackupControls';
import { importMarkdownFiles, createInitialPreset } from '../import/markdown-import';
import { shouldAutoImportLocalSources } from '../import/local-source-import';
import { SECTION_DEFINITIONS, type ImportPreview, type ProfilePreset, type ResumeEntry, type ResumeField, type ResumeSectionId, type ResumeWorkspace, type SectionVariant, type SiteConfig, type SiteId } from '../profile/model';
import { loadWorkspace, saveWorkspace, WorkspaceConflictError } from '../profile/repository';
import { applyDefaultSiteUrlOverrides, normalizeSiteUrlOverrides } from '../sites/catalog';
import { createSyncRequest, syncPayloadMatches, type SyncRequest, type SyncResult } from '../sync/protocol';
import { sendSyncRequest } from '../sync/extension-client';
import SyncReviewPanel from '../sync/SyncReviewPanel';
import PresetEditor from './PresetEditor';
import SectionEditor from './SectionEditor';
import SiteMappingPanel from './SiteMappingPanel';

const SOURCE_SLOTS = [
  { label: '1순위 · Konsla99 일반 이력서', fileName: 'portfolio_input.md', path: 'Konsla99.git.io\\portfolio_input.md' },
  { label: '2순위 · Konsla99 AI 특화 이력서', fileName: 'other_input.md', path: 'Konsla99.git.io\\other_input.md' },
  { label: '3순위 · AI PPT 로컬 대체본 일반 이력서', fileName: 'portfolio_input.md', path: 'ppt\\input\\portfolio_input.md' },
  { label: '4순위 · AI PPT 로컬 대체본 AI 특화 이력서', fileName: 'portfolio_AI_input.md', path: 'ppt\\input\\portfolio_AI_input.md' },
];

type SaveState = 'loading' | 'empty' | 'saving' | 'saved' | 'error';

function createId(prefix: string) {
  return `${prefix}-${globalThis.crypto?.randomUUID?.() ?? Math.random().toString(36).slice(2)}`;
}

function nextUpdatedAt(previous: number) {
  return Math.max(Date.now(), previous + 1);
}

function copyRef(ref: ResumeField['sourceRefs'][number]) {
  return { ...ref, headingPath: [...ref.headingPath] };
}

function duplicateVariant(variant: SectionVariant, label: string): SectionVariant {
  return {
    ...variant,
    id: createId('variant'),
    label,
    origin: 'user',
    sourceRefs: variant.sourceRefs.map(copyRef),
    entries: variant.entries.map((entry) => ({
      ...entry,
      id: createId('entry'),
      sourceRefs: entry.sourceRefs.map(copyRef),
      fields: entry.fields.map((field) => ({ ...field, id: createId('field'), sourceRefs: field.sourceRefs.map(copyRef) })),
    })),
  };
}

function duplicatePreset(preset: ProfilePreset, variants: SectionVariant[], name: string) {
  const copiedVariants: SectionVariant[] = [];
  const sectionVariantIds: ProfilePreset['sectionVariantIds'] = {};
  for (const section of SECTION_DEFINITIONS) {
    const sourceId = preset.sectionVariantIds[section.id];
    const sourceVariant = variants.find((variant) => variant.id === sourceId);
    if (!sourceVariant) continue;
    const copied = duplicateVariant(sourceVariant, `${section.label} · ${name}`);
    copiedVariants.push(copied);
    sectionVariantIds[section.id] = copied.id;
  }
  return { preset: { id: createId('preset'), name, sectionVariantIds }, variants: copiedVariants };
}

function emptyVariant(sectionId: ResumeSectionId): SectionVariant {
  const section = SECTION_DEFINITIONS.find((item) => item.id === sectionId)!;
  const emptyEntry: ResumeEntry = { id: createId('entry'), title: section.label, fields: [], rawMarkdown: '', sourceRefs: [] };
  return { id: createId('variant'), sectionId, label: `${section.label} · 새 대안`, entries: [emptyEntry], sourceRefs: [], origin: 'user' };
}

function sourceLabels() {
  return [
    'Konsla99 · 일반 이력서',
    'Konsla99 · AI 특화 이력서',
    'AI PPT 로컬 대체본 · 일반 이력서',
    'AI PPT 로컬 대체본 · AI 특화 이력서',
  ];
}

export default function ResumeWorkspacePage() {
  const [workspace, setWorkspace] = useState<ResumeWorkspace | null>(null);
  const [ready, setReady] = useState(false);
  const [saveState, setSaveState] = useState<SaveState>('loading');
  const [savedAt, setSavedAt] = useState<number | null>(null);
  const [loadError, setLoadError] = useState('');
  const [files, setFiles] = useState<Array<File | null>>(() => SOURCE_SLOTS.map(() => null));
  const [preview, setPreview] = useState<ImportPreview | null>(null);
  const [importError, setImportError] = useState('');
  const [isImporting, setIsImporting] = useState(false);
  const [showImporter, setShowImporter] = useState(true);
  const [syncingSiteId, setSyncingSiteId] = useState<SiteId | null>(null);
  const [syncMessage, setSyncMessage] = useState('');
  const [syncReview, setSyncReview] = useState<{ request: SyncRequest; result: SyncResult } | null>(null);
  const [siteUrlOverrides, setSiteUrlOverrides] = useState<Partial<Record<SiteId, string>>>({});
  const autoImportAttempted = useRef(false);
  const savedSiteUrlsAttempted = useRef(false);
  const saveGeneration = useRef(0);
  const persistedUpdatedAt = useRef(0);
  const saveQueue = useRef(Promise.resolve());
  const workspaceChannel = useRef<BroadcastChannel | null>(null);
  const tabInstanceId = useRef(createId('tab'));

  const persistWorkspace = (candidate: ResumeWorkspace, generation: number) => {
    const write = saveQueue.current.catch(() => undefined).then(async () => {
      if (candidate.updatedAt <= persistedUpdatedAt.current) return;
      await saveWorkspace(candidate, persistedUpdatedAt.current);
      persistedUpdatedAt.current = candidate.updatedAt;
      workspaceChannel.current?.postMessage({
        type: 'workspace-saved',
        sourceTabId: tabInstanceId.current,
        updatedAt: candidate.updatedAt,
      });
    });
    saveQueue.current = write.then(() => undefined, () => undefined);
    return write.then(() => {
      if (generation !== saveGeneration.current) return;
      setSavedAt(candidate.updatedAt);
      setSaveState('saved');
    });
  };

  useEffect(() => {
    let cancelled = false;
    loadWorkspace().then((stored) => {
      if (cancelled) return;
      persistedUpdatedAt.current = stored?.updatedAt ?? 0;
      setWorkspace(stored);
      setSaveState(stored ? 'saved' : 'empty');
      setSavedAt(stored?.updatedAt ?? null);
      setShowImporter(!stored);
      setReady(true);
    }).catch((error: unknown) => {
      if (cancelled) return;
      setLoadError(error instanceof Error ? error.message : '저장된 이력서를 읽지 못했습니다.');
      setSaveState('error');
      setReady(true);
    });
    return () => { cancelled = true; };
  }, []);

  useEffect(() => {
    if (!ready || typeof BroadcastChannel === 'undefined') return;
    const channel = new BroadcastChannel('autoresume-workspace-updates');
    workspaceChannel.current = channel;
    channel.onmessage = (event: MessageEvent<{ type?: string; sourceTabId?: string; updatedAt?: number }>) => {
      const message = event.data;
      if (message?.type !== 'workspace-saved' || message.sourceTabId === tabInstanceId.current ||
        typeof message.updatedAt !== 'number' || message.updatedAt <= persistedUpdatedAt.current) return;
      setLoadError('다른 AutoResume 탭에서 최신 이력서를 저장했습니다. 현재 편집을 덮어쓰지 않도록 자동 저장이 차단됩니다. JSON 백업 후 새로고침하세요.');
      setSaveState('error');
    };
    return () => {
      channel.close();
      workspaceChannel.current = null;
    };
  }, [ready]);

  useEffect(() => {
    if (!ready || !workspace || !shouldAutoImportLocalSources(window.location.hostname, window.location.port) || savedSiteUrlsAttempted.current) return;
    savedSiteUrlsAttempted.current = true;
    fetch('/__autoresume/site-urls', { cache: 'no-store' }).then(async (response) => {
      if (!response.ok) return {};
      return normalizeSiteUrlOverrides(await response.json());
    }).then((overrides) => {
      setWorkspace((current) => {
        if (!current) return current;
        const sites = applyDefaultSiteUrlOverrides(current.sites, overrides);
        const changed = Object.keys(sites).some((siteId) =>
          sites[siteId as SiteId].editUrl !== current.sites[siteId as SiteId].editUrl);
        return changed ? { ...current, sites, updatedAt: nextUpdatedAt(current.updatedAt) } : current;
      });
    }).catch(() => {
      // Local URL defaults are optional; saved workspace values remain usable.
    });
  }, [ready, workspace]);

  useEffect(() => {
    if (!ready || workspace || !shouldAutoImportLocalSources(window.location.hostname, window.location.port) || autoImportAttempted.current) return;
    autoImportAttempted.current = true;
    Promise.all([
      fetch('/__autoresume/sources', { cache: 'no-store' }),
      fetch('/__autoresume/site-urls', { cache: 'no-store' }).catch(() => null),
    ]).then(async ([response, siteUrlResponse]) => {
      const body = await response.json() as Array<{ sourceLabel: string; fileName: string; lastModified: number; text: string }> | { error?: string };
      if (!response.ok || !Array.isArray(body)) throw new Error(!Array.isArray(body) ? body.error ?? '지정된 원본을 불러오지 못했습니다.' : '지정된 원본을 불러오지 못했습니다.');
      const sources = body as Array<{ sourceLabel: string; fileName: string; lastModified: number; text: string }>;
      if (sources.length !== SOURCE_SLOTS.length) throw new Error('지정된 원본 파일이 네 개 모두 있는지 확인해 주세요.');
      const siteUrlBody = siteUrlResponse?.ok ? await siteUrlResponse.json().catch(() => ({})) : {};
      setSiteUrlOverrides(normalizeSiteUrlOverrides(siteUrlBody));
      const localFiles = sources.map((source) => new File([source.text], source.fileName, { lastModified: source.lastModified }));
      const previewResult = await importMarkdownFiles(localFiles, sources.map((source) => source.sourceLabel));
      setFiles(localFiles);
      setPreview(previewResult);
      setImportError('');
    }).catch((error: unknown) => {
      setImportError(error instanceof Error ? `${error.message} 파일 선택 칸에서 직접 지정할 수 있습니다.` : '자동 자료 가져오기에 실패했습니다. 파일 선택 칸에서 직접 지정해 주세요.');
    });
  }, [ready, workspace]);

  useEffect(() => {
    if (!ready || !workspace) return;
    const generation = ++saveGeneration.current;
    if (workspace.updatedAt <= persistedUpdatedAt.current) return;
    setSaveState('saving');
    const timer = window.setTimeout(() => {
      persistWorkspace(workspace, generation).catch((error: unknown) => {
        if (generation !== saveGeneration.current) return;
        setLoadError(error instanceof WorkspaceConflictError
          ? error.message
          : error instanceof Error ? error.message : '로컬 저장에 실패했습니다.');
        setSaveState('error');
      });
    }, 300);
    return () => window.clearTimeout(timer);
  }, [ready, workspace]);

  useEffect(() => {
    if (!workspace) return;
    const flushPendingSave = () => {
      if (workspace.updatedAt <= persistedUpdatedAt.current) return;
      const generation = ++saveGeneration.current;
      void persistWorkspace(workspace, generation).catch((error: unknown) => {
        if (generation !== saveGeneration.current) return;
        setLoadError(error instanceof WorkspaceConflictError
          ? error.message
          : error instanceof Error ? error.message : '로컬 저장에 실패했습니다.');
        setSaveState('error');
      });
    };
    window.addEventListener('pagehide', flushPendingSave);
    return () => window.removeEventListener('pagehide', flushPendingSave);
  }, [workspace]);

  const activePreset = useMemo(
    () => workspace?.presets.find((preset) => preset.id === workspace.activePresetId) ?? workspace?.presets[0] ?? null,
    [workspace],
  );

  const changeFiles = (index: number, event: ChangeEvent<HTMLInputElement>) => {
    const selected = event.target.files?.[0] ?? null;
    setFiles((current) => current.map((file, position) => position === index ? selected : file));
    setPreview(null);
    setImportError('');
  };

  const createPreview = async () => {
    if (files.some((file) => file === null)) {
      setImportError('기본 선택안을 만들려면 네 파일을 각 우선순위에 지정해 주세요.');
      return;
    }
    const wrongName = files.find((file, index) => file?.name.toLocaleLowerCase() !== SOURCE_SLOTS[index].fileName.toLocaleLowerCase());
    if (wrongName) {
      setImportError('선택한 파일 이름이 지정 경로의 파일과 다릅니다. 각 파일 선택 칸의 경로와 이름을 확인해 주세요.');
      return;
    }
    setIsImporting(true);
    setImportError('');
    try {
      const previewResult = await importMarkdownFiles(files as File[], sourceLabels());
      if (previewResult.variants.length === 0) throw new Error('인식된 섹션이 없습니다. Markdown 문서의 제목 형식을 확인해 주세요.');
      setPreview(previewResult);
    } catch (error) {
      setImportError(error instanceof Error ? error.message : 'Markdown 자료를 읽지 못했습니다.');
    } finally {
      setIsImporting(false);
    }
  };

  const saveInitialWorkspace = () => {
    if (!preview) return;
    if (workspace && !window.confirm('현재 저장된 이력서와 선택안을 새로 가져온 내용으로 교체할까요? JSON 백업을 먼저 만들 수 있습니다.')) return;
    const initialWorkspace = createInitialPreset(preview, siteUrlOverrides);
    setWorkspace({ ...initialWorkspace, updatedAt: nextUpdatedAt(workspace?.updatedAt ?? 0) });
    setPreview(null);
    setShowImporter(false);
    setSyncMessage('첫 기본안과 출처별 대안을 만들었습니다. 변경 내용은 이 브라우저에 자동 저장됩니다.');
  };

  const moveSourcePriority = (index: number, direction: -1 | 1) => {
    if (!preview) return;
    const sourceOrder = [...preview.sourceOrder];
    const target = index + direction;
    if (target < 0 || target >= sourceOrder.length) return;
    [sourceOrder[index], sourceOrder[target]] = [sourceOrder[target], sourceOrder[index]];
    const priority = new Map(sourceOrder.map((source, position) => [source.sourceLabel, position]));
    const sourcePriority = (label: string) => priority.get(label) ?? Number.MAX_SAFE_INTEGER;
    setPreview({
      ...preview,
      sourceOrder,
      variants: [...preview.variants].sort((a, b) => sourcePriority(a.sourceRefs[0]?.sourceLabel ?? '') - sourcePriority(b.sourceRefs[0]?.sourceLabel ?? '')),
      documents: [...preview.documents].sort((a, b) => sourcePriority(a.sourceRef.sourceLabel) - sourcePriority(b.sourceRef.sourceLabel)),
      conflicts: preview.conflicts.map((conflict) => ({
        ...conflict,
        values: [...conflict.values].sort((a, b) => sourcePriority(a.sourceRefs[0]?.sourceLabel ?? '') - sourcePriority(b.sourceRefs[0]?.sourceLabel ?? '')),
      })),
    });
  };

  const updateWorkspace = (update: (current: ResumeWorkspace) => ResumeWorkspace) => {
    setWorkspace((current) => current ? { ...update(current), updatedAt: nextUpdatedAt(current.updatedAt) } : current);
  };

  const selectPreset = (presetId: string) => updateWorkspace((current) => ({ ...current, activePresetId: presetId }));

  const renamePreset = (name: string) => {
    if (!activePreset) return;
    updateWorkspace((current) => ({
      ...current,
      presets: current.presets.map((preset) => preset.id === activePreset.id ? { ...preset, name } : preset),
    }));
  };

  const createPreset = (name: string) => {
    if (!workspace || !activePreset || !name.trim()) return;
    const copy = duplicatePreset(activePreset, workspace.variants, name.trim());
    updateWorkspace((current) => ({
      ...current,
      variants: [...current.variants, ...copy.variants],
      presets: [...current.presets, copy.preset],
      activePresetId: copy.preset.id,
      sites: Object.fromEntries(Object.entries(current.sites).map(([siteId, config]) => [siteId, { ...config }])) as ResumeWorkspace['sites'],
    }));
  };

  const deletePreset = () => {
    if (!workspace || !activePreset || workspace.presets.length < 2) return;
    const remaining = workspace.presets.filter((preset) => preset.id !== activePreset.id);
    const next = remaining[0];
    updateWorkspace((current) => ({
      ...current,
      presets: remaining,
      activePresetId: next.id,
      sites: Object.fromEntries(Object.entries(current.sites).map(([siteId, config]) => [
        siteId,
        config.presetId === activePreset.id ? { ...config, presetId: next.id } : config,
      ])) as ResumeWorkspace['sites'],
    }));
  };

  const selectSectionVariant = (sectionId: ResumeSectionId, variantId: string) => {
    if (!activePreset) return;
    updateWorkspace((current) => ({
      ...current,
      presets: current.presets.map((preset) => preset.id === activePreset.id
        ? { ...preset, sectionVariantIds: { ...preset.sectionVariantIds, [sectionId]: variantId } }
        : preset),
    }));
  };

  const changeVariant = (variant: SectionVariant) => updateWorkspace((current) => ({
    ...current,
    variants: current.variants.map((item) => item.id === variant.id ? variant : item),
  }));

  const renameSectionVariant = (variantId: string, label: string) => {
    const normalizedLabel = label.trim();
    if (!normalizedLabel) return;
    updateWorkspace((current) => ({
      ...current,
      variants: current.variants.map((variant) => variant.id === variantId ? { ...variant, label: normalizedLabel } : variant),
    }));
  };

  const deleteSectionVariant = (variantId: string) => {
    if (!workspace) return;
    const target = workspace.variants.find((variant) => variant.id === variantId);
    if (!target) return;
    const referenceCount = workspace.presets.filter((preset) => preset.sectionVariantIds[target.sectionId] === variantId).length;
    const sectionLabel = SECTION_DEFINITIONS.find((section) => section.id === target.sectionId)?.label ?? target.sectionId;
    const effect = referenceCount > 0
      ? `${referenceCount}개 프로필 선택안에서 ${sectionLabel} 섹션의 연결이 제거됩니다.`
      : '이 대안을 참조하는 프로필 선택안은 없습니다.';
    const confirmed = window.confirm(`“${target.label}” 대안을 삭제할까요? ${effect} 원본 문서와 출처는 보존됩니다.`);
    if (!confirmed) return;

    updateWorkspace((current) => ({
      ...current,
      variants: current.variants.filter((variant) => variant.id !== variantId),
      presets: current.presets.map((preset) => {
        if (preset.sectionVariantIds[target.sectionId] !== variantId) return preset;
        const sectionVariantIds = { ...preset.sectionVariantIds };
        delete sectionVariantIds[target.sectionId];
        return { ...preset, sectionVariantIds };
      }),
    }));
  };

  const createSectionVariant = (sectionId: ResumeSectionId) => {
    if (!workspace || !activePreset) return;
    const selectedId = activePreset.sectionVariantIds[sectionId];
    const selected = workspace.variants.find((variant) => variant.id === selectedId);
    const sectionLabel = SECTION_DEFINITIONS.find((item) => item.id === sectionId)?.label ?? sectionId;
    const variant = selected
      ? duplicateVariant(selected, `${sectionLabel} · 대안 ${workspace.variants.filter((item) => item.sectionId === sectionId).length + 1}`)
      : emptyVariant(sectionId);
    updateWorkspace((current) => ({
      ...current,
      variants: [...current.variants, variant],
      presets: current.presets.map((preset) => preset.id === activePreset.id
        ? { ...preset, sectionVariantIds: { ...preset.sectionVariantIds, [sectionId]: variant.id } }
        : preset),
    }));
  };

  const updateSite = (config: SiteConfig) => updateWorkspace((current) => ({
    ...current,
    sites: { ...current.sites, [config.siteId]: config },
  }));

  const handleSync = async (siteId: SiteId) => {
    if (!workspace) return;
    setSyncingSiteId(siteId);
    setSyncMessage('브라우저 확장 프로그램에 연결해 사이트 화면을 확인하고 있습니다.');
    setSyncReview(null);
    try {
      const request = createSyncRequest(workspace, siteId, 'inspect');
      const result = await sendSyncRequest(workspace.extensionId, request);
      const reviewRequest = {
        ...request,
        ...(result.tabId === undefined ? {} : { tabId: result.tabId }),
        ...(result.inspectionId === undefined ? {} : { inspectionId: result.inspectionId }),
      };
      setSyncReview({ request: reviewRequest, result });
      setSyncMessage('사이트 화면 확인이 끝났습니다. 입력 가능한 필드를 확인해 주세요.');
      updateWorkspace((current) => ({
        ...current,
        syncHistory: [{ id: result.requestId, siteId, status: result.status, message: result.message, createdAt: result.completedAt }, ...current.syncHistory].slice(0, 100),
      }));
    } catch (error) {
      setSyncMessage(error instanceof Error ? error.message : '확장 프로그램 연결에 실패했습니다.');
    } finally {
      setSyncingSiteId(null);
    }
  };

  const handleApplySync = async () => {
    if (!workspace || !syncReview?.result.tabId || syncReview.result.status !== 'ready') return;
    const currentRequest = createSyncRequest(workspace, syncReview.request.siteId, 'inspect');
    if (!syncPayloadMatches(syncReview.request, currentRequest)) {
      setSyncReview(null);
      setSyncMessage('검사 후 이력서 내용, 선택안, 사이트 매핑 또는 편집 링크가 변경되었습니다. 해당 사이트를 다시 확인하세요.');
      return;
    }
    setSyncingSiteId(syncReview.request.siteId);
    setSyncMessage('확인한 값만 사이트의 대상 입력란에 넣고 있습니다.');
    try {
      const applyRequest = { ...syncReview.request, requestId: createId('req'), mode: 'apply' as const, tabId: syncReview.result.tabId };
      const result = await sendSyncRequest(workspace.extensionId, applyRequest);
      setSyncReview({ request: applyRequest, result });
      setSyncMessage(result.message);
      updateWorkspace((current) => ({
        ...current,
        syncHistory: [{ id: result.requestId, siteId: result.siteId, status: result.status, message: result.message, createdAt: result.completedAt }, ...current.syncHistory].slice(0, 100),
      }));
    } catch (error) {
      setSyncMessage(error instanceof Error ? error.message : '사이트 입력 중 오류가 발생했습니다.');
    } finally {
      setSyncingSiteId(null);
    }
  };

  if (!ready) return <main className="loading-shell"><div className="spinner" />저장된 이력서를 확인하고 있습니다…</main>;

  const statusLabel = saveState === 'saving' ? '저장 중' : saveState === 'saved' ? '저장됨' : saveState === 'error' ? '저장 오류' : '저장 대기';

  return (
    <div className="app-shell">
      <header className="app-header">
        <a className="brand" href="#top"><span className="brand-mark">A</span><span>AutoResume <span aria-hidden="true">📓</span></span></a>
        <nav className="top-nav" aria-label="주요 메뉴">
          <a href="#resume-content">공통 이력서</a>
          <a href="#sites">사이트 매핑</a>
          <a href="#backup">저장과 백업</a>
        </nav>
        <div className={`save-indicator save-${saveState}`} role="status">
          <span className="save-dot" />{statusLabel}
          {saveState === 'saved' && savedAt && <time>{new Date(savedAt).toLocaleTimeString('ko-KR', { hour: '2-digit', minute: '2-digit' })}</time>}
        </div>
      </header>

      <main id="top" className="main-shell">
        <section className="hero-panel">
          <div>
            <p className="eyebrow">ONE PROFILE · FIVE DESTINATIONS</p>
            <h1>이력서 내용을 한 곳에서 관리하세요.</h1>
            <p className="hero-copy">공통 내용을 편집하고, 선택안별로 다듬어 다섯 사이트의 이력서 섹션에 연결합니다. 모든 자료는 이 브라우저에 저장됩니다.</p>
          </div>
          <div className="hero-stats">
            <span><strong>01</strong> 공통 프로필</span>
            <span><strong>05</strong> 사이트 연결</span>
            <span><strong>∞</strong> 편집 선택안</span>
          </div>
        </section>

        {loadError && <div className="alert alert-error" role="alert">{loadError}</div>}

        {!workspace && (
          <section className="onboarding-card">
            <div className="content-heading">
              <div>
                <p className="eyebrow">첫 실행 · 로컬 가져오기</p>
                <h2>초기 기본안을 만들 자료를 선택하세요.</h2>
                <p className="muted">아래 경로에 있는 네 Markdown 파일을 브라우저에서 직접 읽습니다. 지정된 순서가 기본안의 우선순위입니다. 원본 파일은 수정하거나 서버로 보내지 않습니다.</p>
              </div>
            </div>
            <SourceFilePicker files={files} onChange={changeFiles} />
            <div className="import-actions">
              <button className="button button-primary" type="button" onClick={createPreview} disabled={isImporting || files.some((file) => file === null)}>
                {isImporting ? '자료 읽는 중…' : '자료 미리보기'}
              </button>
              {importError && <p className="error-text" role="alert">{importError}</p>}
            </div>
            {preview && <ImportPreviewCard preview={preview} onCreate={saveInitialWorkspace} onMovePriority={moveSourcePriority} />}
          </section>
        )}

        {workspace && activePreset && (
          <>
            <section className="workspace-notice">
              <div>
                <strong>자동 저장 사용 중</strong>
                <span>수정한 공통 내용, 선택안, 다섯 사이트의 URL과 매핑을 0.3초 뒤 IndexedDB에 저장합니다.</span>
              </div>
              <span className="pill">현재 브라우저에만 저장</span>
            </section>

            {workspace.importReview.conflicts.length > 0 && (
              <details className="review-notice">
                <summary>가져온 자료에서 {workspace.importReview.conflicts.length}개 필드 값이 달라 확인이 필요합니다.</summary>
                <ul>
                  {workspace.importReview.conflicts.map((conflict, index) => (
                    <li key={`${conflict.sectionId}-${conflict.entryTitle}-${conflict.fieldKey}-${index}`}>
                      <strong>{conflict.entryTitle} · {conflict.fieldKey}</strong>
                      {conflict.values.map((item, valueIndex) => <span key={`${valueIndex}-${item.variantId}`}>{item.value} <small>({item.sourceRefs.map((ref) => ref.sourceLabel).join(', ')})</small></span>)}
                    </li>
                  ))}
                </ul>
              </details>
            )}

            <section className="resume-editor-section" id="resume-content">
              <div className="content-heading">
                <div>
                  <p className="eyebrow">공통 이력서</p>
                  <h2>하나의 기준 내용과 여러 선택안</h2>
                  <p className="muted">기본안은 자료 우선순위대로 내용을 합쳤습니다. 각 섹션의 대안을 고르거나 복제하면 선택안별로 따로 수정할 수 있습니다.</p>
                </div>
              </div>

              <PresetEditor
                presets={workspace.presets}
                activePreset={activePreset}
                onSelect={selectPreset}
                onRename={renamePreset}
                onDuplicate={createPreset}
                onDelete={deletePreset}
              />

              <div className="editor-layout">
                <aside className="section-navigation">
                  <p className="eyebrow">섹션 이동</p>
                  {SECTION_DEFINITIONS.map((section) => (
                    <a key={section.id} href={`#section-${section.id}`}>
                      <span>{section.label}</span>
                      {activePreset.sectionVariantIds[section.id] && <span className="nav-check">●</span>}
                    </a>
                  ))}
                </aside>
                <div className="section-editor-list">
                  {SECTION_DEFINITIONS.map((section) => (
                    <SectionEditor
                      key={section.id}
                      sectionId={section.id}
                      variants={workspace.variants.filter((variant) => variant.sectionId === section.id)}
                      selectedVariantId={activePreset.sectionVariantIds[section.id]}
                      sharedPresetCount={activePreset.sectionVariantIds[section.id]
                        ? workspace.presets.filter((preset) => preset.sectionVariantIds[section.id] === activePreset.sectionVariantIds[section.id]).length
                        : 0}
                      onSelectVariant={(variantId) => selectSectionVariant(section.id, variantId)}
                      onChangeVariant={changeVariant}
                      onCreateVariant={createSectionVariant}
                      onRenameVariant={renameSectionVariant}
                      onDeleteVariant={deleteSectionVariant}
                    />
                  ))}
                </div>
              </div>
            </section>

            <SiteMappingPanel
              workspace={workspace}
              onConfigChange={updateSite}
              onExtensionIdChange={(extensionId) => updateWorkspace((current) => ({ ...current, extensionId }))}
              onSync={handleSync}
              syncingSiteId={syncingSiteId}
            />

            {syncReview && <SyncReviewPanel
              request={syncReview.request}
              result={syncReview.result}
              applying={syncingSiteId === syncReview.request.siteId}
              onApply={handleApplySync}
              onClose={() => setSyncReview(null)}
            />}

            {syncMessage && <p className="status-banner" role="status">{syncMessage}</p>}

            <details className="reimport-panel" open={showImporter} onToggle={(event) => setShowImporter(event.currentTarget.open)}>
              <summary>원본 Markdown 다시 가져오기</summary>
              <p className="muted">현재 자료와 대안은 새로 가져온 자료로 교체됩니다. 기존 데이터가 필요하면 먼저 JSON 백업을 다운로드하세요.</p>
              <SourceFilePicker files={files} onChange={changeFiles} />
              <div className="import-actions">
                <button className="button button-secondary" type="button" onClick={createPreview} disabled={isImporting || files.some((file) => file === null)}>
                  {isImporting ? '자료 읽는 중…' : '새 자료 미리보기'}
                </button>
                {importError && <p className="error-text" role="alert">{importError}</p>}
              </div>
              {preview && <ImportPreviewCard preview={preview} onCreate={saveInitialWorkspace} onMovePriority={moveSourcePriority} />}
            </details>
          </>
        )}
        <BackupControls
          workspace={workspace}
          onReplace={(imported) => {
            setWorkspace({ ...imported, updatedAt: nextUpdatedAt(workspace?.updatedAt ?? 0) });
            setShowImporter(false);
            setPreview(null);
            setSyncMessage('');
          }}
        />
      </main>

      <footer className="app-footer">
        <span>AutoResume 📓</span>
        <span>로컬 우선 · 브라우저 IndexedDB · JSON 백업 지원</span>
      </footer>
    </div>
  );
}

function SourceFilePicker({ files, onChange }: { files: Array<File | null>; onChange: (index: number, event: ChangeEvent<HTMLInputElement>) => void }) {
  return (
    <div className="source-picker-grid">
      {SOURCE_SLOTS.map((slot, index) => (
        <label className="source-picker-slot" key={`${slot.label}-${index}`}>
          <span className="source-order">0{index + 1}</span>
          <span className="source-slot-title">{slot.label}</span>
          <small className="source-path">{slot.path}</small>
          <input type="file" accept=".md,text/markdown,text/plain" onChange={(event) => onChange(index, event)} />
          <span className={files[index] ? 'file-selected' : 'file-empty'}>{files[index]?.name ?? 'Markdown 파일 선택'}</span>
        </label>
      ))}
    </div>
  );
}

function ImportPreviewCard({ preview, onCreate, onMovePriority }: { preview: ImportPreview; onCreate: () => void; onMovePriority: (index: number, direction: -1 | 1) => void }) {
  const counts = SECTION_DEFINITIONS.map((section) => ({
    ...section,
    variants: preview.variants.filter((variant) => variant.sectionId === section.id),
    entries: preview.variants.filter((variant) => variant.sectionId === section.id).reduce((total, variant) => total + variant.entries.length, 0),
  })).filter((section) => section.variants.length > 0);

  return (
    <section className="import-preview-card">
      <div className="import-preview-heading">
        <div>
          <p className="eyebrow">미리보기</p>
          <h3>기본안 생성 전 자료 구조를 확인하세요.</h3>
        </div>
        <span className="pill pill-accent">{preview.variants.length}개 출처 대안</span>
      </div>
      <ol className="source-order-list">
        {preview.sourceOrder.map((source, index) => (
          <li key={`${source.sourceLabel}-${index}`}>
            <div><strong>{source.sourceLabel}</strong> · {source.fileName}</div>
            <span className="priority-actions">
              <button type="button" aria-label={`${source.sourceLabel} 우선순위 올리기`} onClick={() => onMovePriority(index, -1)} disabled={index === 0}>↑</button>
              <button type="button" aria-label={`${source.sourceLabel} 우선순위 내리기`} onClick={() => onMovePriority(index, 1)} disabled={index === preview.sourceOrder.length - 1}>↓</button>
            </span>
          </li>
        ))}
      </ol>
      <div className="section-counts">
        {counts.map((section) => <span key={section.id}><strong>{section.label}</strong>{section.entries}개 항목 · {section.variants.length}개 출처안</span>)}
      </div>
      <p className="review-counts">다른 값 {preview.conflicts.length}개 · 중복 후보 {preview.duplicateCandidates.length}개. 다른 문안은 병합하지 않고 출처별 대안에 남깁니다.</p>
      <button className="button button-primary" type="button" onClick={onCreate}>첫 기본안 만들기 및 저장</button>
    </section>
  );
}
