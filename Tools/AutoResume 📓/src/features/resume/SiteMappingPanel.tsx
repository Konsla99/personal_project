import { useMemo, useState } from 'react';
import { SECTION_DEFINITIONS, type ResumeField, type ResumeSectionId, type ResumeWorkspace, type SiteConfig, type SiteId } from '../profile/model';
import { SITE_CATALOG, sectionFieldMappingKey, siteFieldLabel } from '../sites/catalog';

interface SiteMappingPanelProps {
  workspace: ResumeWorkspace;
  onConfigChange: (config: SiteConfig) => void;
  onExtensionIdChange: (extensionId: string) => void;
  onSync: (siteId: SiteId) => void;
  syncingSiteId: SiteId | null;
}

interface MappedField {
  sectionId: ResumeSectionId;
  entryId: string;
  entryTitle: string;
  entryContext: string;
  field: ResumeField;
  targetLabel: string;
  targetOccurrence: number;
  targetCount: number;
  mappingKey: string;
}

function normalizeTargetLabel(value: string): string {
  return value.normalize('NFC').toLocaleLowerCase('ko-KR').replace(/[^\p{L}\p{N}]/gu, '');
}

function fieldsFor(workspace: ResumeWorkspace, config: SiteConfig): MappedField[] {
  const preset = workspace.presets.find((item) => item.id === config.presetId);
  if (!preset) return [];
  const fields = config.enabledSections.flatMap((sectionId) => {
    const variant = workspace.variants.find((item) => item.id === preset.sectionVariantIds[sectionId]);
    return (variant?.entries ?? []).flatMap((entry) => entry.fields
      .filter((field) => Boolean(field.value.trim()))
      .map((field) => ({
        sectionId,
        entryId: entry.id,
        entryTitle: entry.title,
        entryContext: [entry.title, entry.fields.find((item) => item.key === 'period')?.value].filter(Boolean).join(' · '),
        field,
        targetLabel: siteFieldLabel(config, sectionId, field.key),
        targetOccurrence: 1,
        targetCount: 1,
        mappingKey: `${entry.id}:${field.id}`,
      })));
  });
  const byLabel = new Map<string, MappedField[]>();
  for (const field of fields) {
    const normalized = normalizeTargetLabel(field.targetLabel);
    if (!normalized) continue;
    byLabel.set(normalized, [...(byLabel.get(normalized) ?? []), field]);
  }
  return fields.map((field) => {
    const group = byLabel.get(normalizeTargetLabel(field.targetLabel));
    if (!group) return field;
    return {
      ...field,
      targetOccurrence: config.fieldOccurrences?.[field.mappingKey] ?? group.indexOf(field) + 1,
      targetCount: group.length,
    };
  });
}

export default function SiteMappingPanel({ workspace, onConfigChange, onExtensionIdChange, onSync, syncingSiteId }: SiteMappingPanelProps) {
  const [copyMessage, setCopyMessage] = useState('');
  const catalogsById = useMemo(() => new Map(SITE_CATALOG.map((site) => [site.id, site])), []);

  const updateConfig = (siteId: SiteId, update: Partial<SiteConfig>) => {
    onConfigChange({ ...workspace.sites[siteId], ...update });
  };

  const copyText = async (siteId: SiteId, fields: MappedField[]) => {
    const text = fields.map(({ entryTitle, field, targetLabel }) => `${targetLabel || field.label}${entryTitle ? ` (${entryTitle})` : ''}\n${field.value}`).join('\n\n');
    try {
      await navigator.clipboard.writeText(text);
      setCopyMessage(`${catalogsById.get(siteId)?.name} 매핑 내용을 복사했습니다.`);
    } catch {
      setCopyMessage('클립보드 접근이 차단되었습니다. 브라우저 주소가 HTTPS 또는 localhost인지 확인하세요.');
    }
  };

  return (
    <section className="site-mapping-section" id="sites">
      <div className="content-heading">
        <div>
          <p className="eyebrow">5개 사이트 통합 매핑</p>
          <h2>사이트별 적용 내용</h2>
          <p className="muted">한 프로필 선택안의 공통 섹션을 각 사이트 이름과 필드에 연결합니다. 대상 필드명은 화면을 보고 수정할 수 있습니다.</p>
        </div>
      </div>

      <div className="extension-setup">
        <label>
          <span>AutoResume 확장 프로그램 ID</span>
          <input
            value={workspace.extensionId}
            onChange={(event) => onExtensionIdChange(event.target.value.trim())}
            placeholder="Chrome/Edge 확장 프로그램 관리 화면의 ID"
            spellCheck={false}
          />
        </label>
        <p className="hint">확장 프로그램은 브라우저에서 실행됩니다. 이 ID는 이 브라우저에만 저장되며 로그인 정보는 읽거나 저장하지 않습니다.</p>
      </div>

      <div className="site-grid">
        {SITE_CATALOG.map((site) => {
          const config = workspace.sites[site.id];
          const mappedFields = fieldsFor(workspace, config);
          const fieldKeys = [...new Set(mappedFields.map(({ sectionId, field }) => sectionFieldMappingKey(sectionId, field.key)))];
          const occurrenceGroups = new Map<string, MappedField[]>();
          for (const field of mappedFields) {
            const labelKey = normalizeTargetLabel(field.targetLabel);
            if (!labelKey) continue;
            occurrenceGroups.set(labelKey, [...(occurrenceGroups.get(labelKey) ?? []), field]);
          }
          const repeatedMappings = [...occurrenceGroups.entries()].filter(([, fields]) => fields.length > 1);
          const blocked = site.policy === 'permission-required';
          const unmappedCount = mappedFields.filter(({ targetLabel }) => !targetLabel.trim()).length;
          const lastRun = workspace.syncHistory.find((item) => item.siteId === site.id);

          return (
            <article className="site-card" key={site.id}>
              <header className="site-card-heading">
                <div>
                  <p className="eyebrow">이력서 연결</p>
                  <h3>{site.name}</h3>
                </div>
                <span className={`policy-badge ${blocked ? 'policy-locked' : 'policy-ready'}`}>
                  {blocked ? '자동 입력 보류' : '사용자 시작 방식'}
                </span>
              </header>

              <label className="wide-label">
                <span>이력서 편집 링크</span>
                <input value={config.editUrl} onChange={(event) => updateConfig(site.id, { editUrl: event.target.value })} />
              </label>

              <label className="wide-label">
                <span>적용할 프로필 선택안</span>
                <select value={config.presetId} onChange={(event) => updateConfig(site.id, { presetId: event.target.value })}>
                  {workspace.presets.map((preset) => <option key={preset.id} value={preset.id}>{preset.name}</option>)}
                </select>
              </label>

              <fieldset className="section-toggles">
                <legend>이 사이트에 반영할 섹션</legend>
                <div className="toggle-grid">
                  {SECTION_DEFINITIONS.filter((section) => section.id !== 'unclassified').map((section) => (
                    <label className="check-label" key={section.id}>
                      <input
                        type="checkbox"
                        checked={config.enabledSections.includes(section.id)}
                        onChange={(event) => {
                          const enabledSections = event.target.checked
                            ? [...config.enabledSections, section.id]
                            : config.enabledSections.filter((item) => item !== section.id);
                          updateConfig(site.id, { enabledSections });
                        }}
                      />
                      <span>{site.sectionLabels[section.id] || section.label}</span>
                    </label>
                  ))}
                </div>
              </fieldset>

              <details className="mapping-details">
                <summary>필드 매핑 편집 · {mappedFields.length}개 값{unmappedCount > 0 ? ` · 대상 미설정 ${unmappedCount}` : ''}</summary>
                <div className="mapping-fields">
                  {fieldKeys.map((fieldKey) => {
                    const sample = mappedFields.find(({ sectionId, field }) => sectionFieldMappingKey(sectionId, field.key) === fieldKey)!;
                    const legacyKey = sample.field.key;
                    const displaySection = site.sectionLabels[sample.sectionId] || SECTION_DEFINITIONS.find((section) => section.id === sample.sectionId)?.label || sample.sectionId;
                    return (
                      <label key={fieldKey}>
                        <span>{displaySection} · {sample.field.label} <small>{legacyKey}</small></span>
                        <input
                          value={config.fieldMappings[fieldKey] ?? config.fieldMappings[legacyKey] ?? ''}
                          onChange={(event) => updateConfig(site.id, { fieldMappings: { ...config.fieldMappings, [fieldKey]: event.target.value } })}
                          placeholder="대상 사이트의 필드명"
                        />
                      </label>
                    );
                  })}
                  {fieldKeys.length === 0 && <p className="muted">선택한 섹션에 채워진 값이 없습니다.</p>}
                </div>
                {repeatedMappings.length > 0 && (
                  <div className="repeated-field-mappings">
                    <h4>반복 입력란 순서 지정</h4>
                    <p className="hint">같은 이름의 입력란이 여러 개라면, 각 이력 항목이 들어갈 화면 순서를 지정합니다. 사이트 화면의 항목 순서와 맞춰 주세요.</p>
                    {repeatedMappings.map(([labelKey, fields]) => (
                      <fieldset key={labelKey} className="occurrence-group">
                        <legend>{fields[0].targetLabel} · {fields.length}개 입력란</legend>
                        {new Set(fields.map((field) => field.targetOccurrence)).size !== fields.length && (
                          <p className="error-text" role="alert">화면 입력란 순번이 겹쳤습니다. 각 항목에 서로 다른 순번을 선택해 주세요.</p>
                        )}
                        {fields.map((mappedField) => {
                          return (
                            <label key={mappedField.mappingKey}>
                              <span>{mappedField.entryContext} · {mappedField.field.label}</span>
                              <select
                                value={mappedField.targetOccurrence}
                                onChange={(event) => updateConfig(site.id, {
                                  fieldOccurrences: {
                                    ...(config.fieldOccurrences ?? {}),
                                    [mappedField.mappingKey]: Number(event.target.value),
                                  },
                                })}
                              >
                                {fields.map((_, index) => (
                                  <option key={index + 1} value={index + 1}>
                                    화면 입력란 {index + 1}
                                  </option>
                                ))}
                              </select>
                            </label>
                          );
                        })}
                      </fieldset>
                    ))}
                  </div>
                )}
              </details>

              <details className="mapping-preview">
                <summary>매핑 미리보기</summary>
                <div className="preview-field-list">
                  {mappedFields.map(({ sectionId, entryTitle, field, targetLabel, targetOccurrence, targetCount }, index) => (
                    <div className="preview-field" key={`${field.id}-${index}`}>
                      <span className="preview-section">{site.sectionLabels[sectionId] || sectionId}</span>
                      <strong>{targetLabel || `대상 미설정 · ${field.label}`}</strong>
                      <small>{entryTitle}</small>
                      {targetCount > 1 && <small>화면 입력란 {targetOccurrence} / {targetCount}</small>}
                      <p>{field.value}</p>
                    </div>
                  ))}
                  {mappedFields.length === 0 && <p className="muted">표시할 매핑 값이 없습니다.</p>}
                </div>
              </details>

              <p className="site-policy-note">{site.policyNote}</p>
              {lastRun && <p className="site-history-note">최근 처리: {new Date(lastRun.createdAt).toLocaleString('ko-KR')} · {lastRun.message}</p>}
              <div className="site-actions">
                <button className="button button-secondary" type="button" onClick={() => copyText(site.id, mappedFields)} disabled={mappedFields.length === 0}>
                  매핑 내용 복사
                </button>
                <button
                  className="button button-primary"
                  type="button"
                  onClick={() => onSync(site.id)}
                  disabled={blocked || syncingSiteId !== null || !config.editUrl || !workspace.extensionId}
                  title={blocked ? '원티드는 사전 서면 허가 전까지 페이지 자동 입력을 사용할 수 없습니다.' : undefined}
                >
                  {syncingSiteId === site.id ? '확인 중…' : blocked ? '자동 입력 잠금' : '페이지 확인 및 적용 검토'}
                </button>
              </div>
            </article>
          );
        })}
      </div>
      {copyMessage && <p className="status-line" role="status">{copyMessage}</p>}
      <p className="hint">사이트의 화면과 필수 입력란을 확인하지 못하면 값은 입력하지 않습니다. 추가 인증이 필요하면 사이트에서 직접 처리합니다.</p>
    </section>
  );
}
