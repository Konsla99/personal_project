import { act } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import SectionEditor from '../../src/features/resume/SectionEditor';
import { createDefaultSiteConfigs } from '../../src/features/sites/catalog';
import { createSyncRequest } from '../../src/features/sync/protocol';
import type { ResumeWorkspace, SectionVariant } from '../../src/features/profile/model';

describe('custom resume fields', () => {
  let container: HTMLDivElement;
  let root: Root;

  beforeEach(() => {
    vi.stubGlobal('IS_REACT_ACT_ENVIRONMENT', true);
    container = document.createElement('div');
    document.body.append(container);
    root = createRoot(container);
  });

  afterEach(async () => {
    await act(async () => root.unmount());
    vi.unstubAllGlobals();
    container.remove();
  });

  it('assigns distinct identities so two added fields can map to different site labels', async () => {
    const initialVariant: SectionVariant = {
      id: 'profile-variant',
      sectionId: 'profile',
      label: 'Profile',
      entries: [{ id: 'profile-entry', title: 'Profile', fields: [], rawMarkdown: '', sourceRefs: [] }],
      sourceRefs: [],
      origin: 'user',
    };
    const onChangeVariant = vi.fn();
    const render = (variant: SectionVariant) => root.render(<SectionEditor
      sectionId="profile"
      variants={[variant]}
      selectedVariantId={variant.id}
      sharedPresetCount={1}
      onSelectVariant={vi.fn()}
      onChangeVariant={onChangeVariant}
      onCreateVariant={vi.fn()}
      onRenameVariant={vi.fn()}
      onDeleteVariant={vi.fn()}
    />);
    await act(async () => render(initialVariant));

    const addButton = () => [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('필드 추가'));
    await act(async () => addButton()?.click());
    const firstVariant = onChangeVariant.mock.calls[0][0] as SectionVariant;
    await act(async () => render(firstVariant));
    await act(async () => addButton()?.click());
    const secondVariant = onChangeVariant.mock.calls[1][0] as SectionVariant;
    const [emailField, portfolioField] = secondVariant.entries[0].fields;
    const preset = { id: 'profile-preset', name: 'Base', sectionVariantIds: { profile: secondVariant.id } };
    const sites = createDefaultSiteConfigs(preset.id, ['profile']);
    sites.jobkorea.fieldMappings = { [emailField.key]: '이메일', [portfolioField.key]: '포트폴리오' };
    const workspace: ResumeWorkspace = {
      schemaVersion: 1,
      updatedAt: 1,
      variants: [secondVariant],
      presets: [preset],
      activePresetId: preset.id,
      sites,
      extensionId: '',
      syncHistory: [],
      sourceDocuments: [],
      importReview: { duplicateCandidates: [], conflicts: [], sourceOrder: [] },
    };
    emailField.value = 'second@example.test';
    portfolioField.value = 'https://portfolio.example.test';

    const request = createSyncRequest(workspace, 'jobkorea', 'inspect');
    const mappedFields = request.sections[0].entries[0].fields;

    expect(emailField.key).not.toBe(portfolioField.key);
    expect(mappedFields.map((field) => field.targetLabel)).toEqual(['이메일', '포트폴리오']);
  });
});
