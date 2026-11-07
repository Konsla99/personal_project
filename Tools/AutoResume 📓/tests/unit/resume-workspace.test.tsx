import 'fake-indexeddb/auto';
import { File as NodeFile } from 'node:buffer';
import { act } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as repository from '../../src/features/profile/repository';
import type { ResumeWorkspace, SectionVariant } from '../../src/features/profile/model';
import { createDefaultSiteConfigs } from '../../src/features/sites/catalog';
import ResumeWorkspacePage from '../../src/features/resume/ResumeWorkspacePage';

const sourceRef = {
  sourceLabel: 'Synthetic UI test source',
  fileName: 'synthetic.md',
  headingPath: ['Resume'],
  modifiedAt: 1,
};

function profileVariant(id: string, value: string): SectionVariant {
  return {
    id,
    sectionId: 'profile',
    label: `개인 프로필 · ${id}`,
    entries: [{
      id: `${id}-entry`,
      title: '프로필',
      fields: [{ id: `${id}-name`, key: 'name', label: '이름', value, sourceRefs: [sourceRef] }],
      rawMarkdown: `# ${value}`,
      sourceRefs: [sourceRef],
    }],
    sourceRefs: [sourceRef],
    origin: 'user',
  };
}

function careerVariant(id: string, period: string, role: string): SectionVariant {
  return {
    id,
    sectionId: 'career',
    label: `경력 · ${id}`,
    entries: [{
      id: `${id}-entry`,
      title: 'Synthetic Company',
      fields: [
        { id: `${id}-period`, key: 'period', label: '기간', value: period, sourceRefs: [sourceRef] },
        { id: `${id}-role`, key: 'role', label: '직급/역할', value: role, sourceRefs: [sourceRef] },
      ],
      rawMarkdown: `# Synthetic Company\n${period}\n${role}`,
      sourceRefs: [sourceRef],
    }],
    sourceRefs: [sourceRef],
    origin: 'user',
  };
}

function makeWorkspace(): ResumeWorkspace {
  const baseVariant = profileVariant('profile-base', 'Synthetic Candidate');
  const alternativeVariant = profileVariant('profile-alternative', 'Synthetic Alternative');
  const baseCareer = careerVariant('career-base', '2020.01 - 2021.01', 'Engineer');
  const alternativeCareer = careerVariant('career-alternative', '2022.01 - 2023.01', 'Senior Engineer');
  const presets: ResumeWorkspace['presets'] = [
    { id: 'preset-base', name: '기본안', sectionVariantIds: { profile: baseVariant.id, career: baseCareer.id } },
    { id: 'preset-alternative', name: '대안', sectionVariantIds: { profile: alternativeVariant.id, career: alternativeCareer.id } },
  ];
  const sites = createDefaultSiteConfigs('preset-base', ['profile', 'career']);
  sites.wanted.presetId = 'preset-alternative';
  return {
    schemaVersion: 1,
    updatedAt: 1,
    variants: [baseVariant, alternativeVariant, baseCareer, alternativeCareer],
    presets,
    activePresetId: 'preset-base',
    sites,
    extensionId: '',
    syncHistory: [],
    sourceDocuments: [{ sourceRef, rawMarkdown: 'Synthetic source document' }],
    importReview: { duplicateCandidates: [], conflicts: [], sourceOrder: [] },
  };
}

function fieldValue(workspace: ResumeWorkspace, variantId: string) {
  return workspace.variants.find((variant) => variant.id === variantId)?.entries[0]?.fields[0]?.value;
}

function fieldTextarea(container: HTMLElement, sectionId: string, fieldLabel: string) {
  return [...container.querySelectorAll<HTMLElement>(`#section-${sectionId} .field-row`)]
    .find((row) => row.querySelector<HTMLInputElement>('.field-label-wrap input')?.value === fieldLabel)
    ?.querySelector<HTMLTextAreaElement>('.field-value-wrap textarea');
}

function pause(milliseconds: number) {
  return act(async () => new Promise((resolve) => setTimeout(resolve, milliseconds)));
}

function changeValue(element: HTMLInputElement | HTMLTextAreaElement, value: string) {
  const setter = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(element), 'value')?.set;
  setter?.call(element, value);
  element.dispatchEvent(new Event('input', { bubbles: true }));
}

function selectValue(element: HTMLSelectElement, value: string) {
  element.value = value;
  element.dispatchEvent(new Event('change', { bubbles: true }));
}

async function waitForSelector(container: HTMLElement, selector: string) {
  const deadline = Date.now() + 1_500;
  while (!container.querySelector(selector) && Date.now() < deadline) await pause(10);
  if (!container.querySelector(selector)) throw new Error(`Timed out waiting for ${selector}`);
}

describe('resume workspace page', () => {
  let container: HTMLDivElement;
  let root: Root | null;

  beforeEach(async () => {
    vi.stubGlobal('IS_REACT_ACT_ENVIRONMENT', true);
    vi.stubGlobal('File', NodeFile);
    container = document.createElement('div');
    document.body.append(container);
    root = createRoot(container);
    await repository.clearWorkspace();
  });

  afterEach(async () => {
    if (root) await act(async () => root?.unmount());
    vi.restoreAllMocks();
    await repository.clearWorkspace();
    vi.unstubAllGlobals();
    container.remove();
  });

  async function renderPage() {
    await act(async () => root?.render(<ResumeWorkspacePage />));
    await waitForSelector(container, '#section-profile');
  }

  it('saves edited career period and role and restores them after the editor is reopened', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();

    const periodField = fieldTextarea(container, 'career', '기간')!;
    const roleField = fieldTextarea(container, 'career', '직급/역할')!;
    expect(periodField.value).toBe('2020.01 - 2021.01');
    expect(roleField.value).toBe('Engineer');
    await act(async () => {
      changeValue(periodField, '2021.02 - 2022.03');
      changeValue(roleField, 'Staff Engineer');
    });
    await pause(350);

    const saved = await repository.loadWorkspace();
    expect(saved?.variants.find((variant) => variant.id === 'career-base')?.entries[0].fields.map((field) => field.value)).toEqual([
      '2021.02 - 2022.03',
      'Staff Engineer',
    ]);

    await act(async () => root?.unmount());
    root = createRoot(container);
    await renderPage();

    expect(fieldTextarea(container, 'career', '기간')?.value).toBe('2021.02 - 2022.03');
    expect(fieldTextarea(container, 'career', '직급/역할')?.value).toBe('Staff Engineer');
  });

  it('keeps the save indicator pending when an older save finishes after a newer edit', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    const saveImmediately = repository.saveWorkspace.bind(repository);
    const pendingWrites: Array<{ workspace: ResumeWorkspace; expectedUpdatedAt: number; finish: () => Promise<void> }> = [];
    vi.spyOn(repository, 'saveWorkspace').mockImplementation((workspace, expectedUpdatedAt) => new Promise<void>((resolve, reject) => {
      pendingWrites.push({
        workspace,
        expectedUpdatedAt,
        finish: async () => {
          try {
            await saveImmediately(workspace, expectedUpdatedAt);
            resolve();
          } catch (error) {
            reject(error);
          }
        },
      });
    }));
    await renderPage();
    const valueField = container.querySelector<HTMLTextAreaElement>('#section-profile .field-row textarea')!;
    await act(async () => changeValue(valueField, 'Older Pending Edit'));
    await pause(350);
    expect(pendingWrites).toHaveLength(1);

    await act(async () => changeValue(valueField, 'Newer Pending Edit'));
    await pause(350);
    expect(pendingWrites).toHaveLength(1);

    await act(async () => pendingWrites[0].finish());
    expect(container.querySelector('.save-indicator')?.textContent).toContain('저장 중');

    await vi.waitFor(() => expect(pendingWrites).toHaveLength(2));

    await act(async () => pendingWrites[1].finish());
    expect(container.querySelector('.save-indicator')?.textContent).toContain('저장됨');
    expect(fieldValue((await repository.loadWorkspace())!, 'profile-base')).toBe('Newer Pending Edit');
  });

  it('does not flush an unedited stale tab over a newer cross-tab save on pagehide', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();
    const staleWorkspace = (await repository.loadWorkspace())!;
    const latestWorkspace: ResumeWorkspace = {
      ...staleWorkspace,
      updatedAt: staleWorkspace.updatedAt + 1,
      variants: staleWorkspace.variants.map((variant) => variant.id === 'profile-base'
        ? { ...variant, entries: variant.entries.map((entry) => ({ ...entry, fields: entry.fields.map((field) => ({ ...field, value: 'Saved from another tab' })) })) }
        : variant),
    };
    await repository.saveWorkspace(latestWorkspace, staleWorkspace.updatedAt);

    await act(async () => window.dispatchEvent(new Event('pagehide')));
    await pause(350);

    expect(fieldValue((await repository.loadWorkspace())!, 'profile-base')).toBe('Saved from another tab');
  });

  it('duplicates the selected alternative so edits do not change the original', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();

    const nameInput = container.querySelector<HTMLInputElement>('input[aria-label="새 선택안 이름"]')!;
    await act(async () => changeValue(nameInput, '지원용'));
    const duplicateButton = [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('현재 선택안 복제'))!;
    await act(async () => duplicateButton.click());

    const valueField = container.querySelector<HTMLTextAreaElement>('#section-profile .field-row textarea')!;
    await act(async () => changeValue(valueField, '지원용 후보'));
    await pause(350);

    const saved = await repository.loadWorkspace();
    expect(saved?.presets).toHaveLength(3);
    expect(saved?.presets.find((preset) => preset.name === '지원용')?.id).toBe(saved?.activePresetId);
    expect(fieldValue(saved!, 'profile-base')).toBe('Synthetic Candidate');
    const duplicateVariantId = saved!.presets.find((preset) => preset.name === '지원용')?.sectionVariantIds.profile;
    expect(duplicateVariantId).not.toBe('profile-base');
    expect(fieldValue(saved!, duplicateVariantId!)).toBe('지원용 후보');
    const duplicateCareerId = saved!.presets.find((preset) => preset.name === '지원용')?.sectionVariantIds.career;
    expect(duplicateCareerId).not.toBe('career-base');
    expect(saved?.variants.find((variant) => variant.id === duplicateCareerId)?.entries[0].fields.map((field) => field.value)).toEqual([
      '2020.01 - 2021.01',
      'Engineer',
    ]);
  });

  it('persists a different profile choice for one site among all five site cards', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();

    const cards = [...container.querySelectorAll<HTMLElement>('.site-card')];
    expect(cards).toHaveLength(5);
    const jobkoreaPreset = [...cards[0].querySelectorAll('label')]
      .find((label) => label.textContent?.includes('적용할 프로필 선택안'))
      ?.querySelector('select');
    expect(jobkoreaPreset).toBeTruthy();
    await act(async () => selectValue(jobkoreaPreset!, 'preset-alternative'));
    await pause(350);

    const saved = await repository.loadWorkspace();
    expect(saved?.sites.jobkorea.presetId).toBe('preset-alternative');
    expect(saved?.sites.saramin.presetId).toBe('preset-base');
    expect(saved?.sites.wanted.presetId).toBe('preset-alternative');
  });

  it('persists the selected career alternative in the active profile preset', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();

    const careerAlternative = container.querySelector<HTMLSelectElement>('#section-career select[aria-label="경력 적용할 대안"]')!;
    await act(async () => selectValue(careerAlternative, 'career-alternative'));
    await pause(350);

    const saved = await repository.loadWorkspace();
    expect(saved?.presets.find((preset) => preset.id === 'preset-base')?.sectionVariantIds.career).toBe('career-alternative');
    expect(saved?.sites.jobkorea.presetId).toBe('preset-base');
    expect(saved?.sites.saramin.presetId).toBe('preset-base');
  });

  it('renames a section alternative and persists the new label', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    await renderPage();

    const nameInput = container.querySelector<HTMLInputElement>('#section-career input[aria-label="경력 대안 이름"]');
    expect(nameInput).toBeTruthy();
    await act(async () => {
      changeValue(nameInput!, '');
      expect(nameInput!.value).toBe('');
      changeValue(nameInput!, '경력 최종안');
      nameInput!.dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    });
    await pause(350);

    const saved = await repository.loadWorkspace();
    expect(saved?.variants.find((variant) => variant.id === 'career-base')?.label).toBe('경력 최종안');
    expect(saved?.variants.find((variant) => variant.id === 'career-alternative')?.label).toBe('경력 · career-alternative');
  });

  it('confirms section-alternative deletion, clears only references, and keeps source documents', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    const confirmation = vi.spyOn(window, 'confirm').mockReturnValue(true);
    await renderPage();

    const deleteButton = container.querySelector<HTMLButtonElement>('#section-career button[aria-label="경력 대안 삭제"]');
    expect(deleteButton).toBeTruthy();
    await act(async () => deleteButton?.click());
    await pause(350);

    expect(confirmation).toHaveBeenCalledOnce();
    const saved = await repository.loadWorkspace();
    expect(saved?.variants.some((variant) => variant.id === 'career-base')).toBe(false);
    expect(saved?.variants.some((variant) => variant.id === 'career-alternative')).toBe(true);
    expect(saved?.presets.find((preset) => preset.id === 'preset-base')?.sectionVariantIds.career).toBeUndefined();
    expect(saved?.presets.find((preset) => preset.id === 'preset-alternative')?.sectionVariantIds.career).toBe('career-alternative');
    expect(saved?.sites.jobkorea.presetId).toBe('preset-base');
    expect(saved?.sites.wanted.presetId).toBe('preset-alternative');
    expect(saved?.sourceDocuments).toEqual([{ sourceRef, rawMarkdown: 'Synthetic source document' }]);
    expect(container.querySelector<HTMLSelectElement>('#section-career select[aria-label="경력 적용할 대안"]')?.value).toBe('');
    expect(container.querySelector('#section-career .empty-section')).toBeTruthy();
  });

  it('keeps a section alternative when the user cancels deletion', async () => {
    await repository.saveWorkspace(makeWorkspace(), 0);
    const confirmation = vi.spyOn(window, 'confirm').mockReturnValue(false);
    await renderPage();

    const deleteButton = container.querySelector<HTMLButtonElement>('#section-career button[aria-label="경력 대안 삭제"]');
    expect(deleteButton).toBeTruthy();
    await act(async () => deleteButton?.click());
    await pause(350);

    expect(confirmation).toHaveBeenCalledOnce();
    const saved = await repository.loadWorkspace();
    expect(saved?.variants.some((variant) => variant.id === 'career-base')).toBe(true);
    expect(saved?.presets.find((preset) => preset.id === 'preset-base')?.sectionVariantIds.career).toBe('career-base');
  });

  it('previews all four source files and reports conflicts and duplicate candidates', async () => {
    await act(async () => root?.render(<ResumeWorkspacePage />));
    await waitForSelector(container, '.onboarding-card');
    const inputs = [...container.querySelectorAll<HTMLInputElement>('input[type="file"]')];
    const content = [
      '# Synthetic Resume\n## Profile\nName: Candidate A',
      '# Synthetic Resume\n## Profile\nName: Candidate A',
      '# Synthetic Resume\n## Profile\nName: Candidate A',
      '# Synthetic Resume\n## Profile\nName: Candidate B',
    ];
    const fileNames = ['portfolio_input.md', 'other_input.md', 'portfolio_input.md', 'portfolio_AI_input.md'];

    for (let index = 0; index < inputs.length; index += 1) {
      const file = new NodeFile([content[index]], fileNames[index], { lastModified: 1 });
      Object.defineProperty(inputs[index], 'files', { configurable: true, value: [file] });
      await act(async () => inputs[index].dispatchEvent(new Event('change', { bubbles: true })));
    }

    const previewButton = [...container.querySelectorAll('button')].find((button) => button.textContent?.trim() === '자료 미리보기')!;
    expect(previewButton.disabled).toBe(false);
    await act(async () => previewButton.click());
    await waitForSelector(container, '.import-preview-card');

    const previewText = container.querySelector('.import-preview-card')?.textContent ?? '';
    expect(previewText).toContain('Konsla99 · 일반 이력서');
    expect(previewText).toContain('Konsla99 · AI 특화 이력서');
    expect(previewText).toContain('AI PPT 로컬 대체본 · 일반 이력서');
    expect(previewText).toContain('AI PPT 로컬 대체본 · AI 특화 이력서');
    expect(previewText).toMatch(/다른 값 [1-9]\d*개/);
    expect(previewText).toMatch(/중복 후보 [1-9]\d*개/);
  });
});
