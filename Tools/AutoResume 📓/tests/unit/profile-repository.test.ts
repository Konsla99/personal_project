import 'fake-indexeddb/auto';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { clearWorkspace, loadWorkspace, saveWorkspace } from '../../src/features/profile/repository';
import type { ResumeWorkspace, SiteId } from '../../src/features/profile/model';

const sourceRef = {
  sourceLabel: 'Synthetic test source',
  fileName: 'fixture.md',
  headingPath: ['Resume', 'Profile'],
  modifiedAt: 1,
};

function makeWorkspace(): ResumeWorkspace {
  const baseVariant = {
    id: 'profile-base',
    sectionId: 'profile' as const,
    label: 'Profile · Base',
    entries: [{
      id: 'profile-base-entry',
      title: 'Profile',
      fields: [{ id: 'base-name', key: 'name' as const, label: 'Name', value: 'Fixture Base', sourceRefs: [sourceRef] }],
      rawMarkdown: 'Synthetic base fixture',
      sourceRefs: [sourceRef],
    }],
    sourceRefs: [sourceRef],
    origin: 'user' as const,
  };
  const alternativeVariant = {
    ...baseVariant,
    id: 'profile-alternative',
    label: 'Profile · Alternative',
    entries: [{
      ...baseVariant.entries[0],
      id: 'profile-alternative-entry',
      fields: [{ id: 'alternative-name', key: 'name' as const, label: 'Name', value: 'Fixture Alternative', sourceRefs: [sourceRef] }],
      rawMarkdown: 'Synthetic alternative fixture',
    }],
  };
  const presets: ResumeWorkspace['presets'] = [
    { id: 'preset-base', name: 'Base', sectionVariantIds: { profile: baseVariant.id } },
    { id: 'preset-alternative', name: 'Alternative', sectionVariantIds: { profile: alternativeVariant.id } },
  ];
  const siteConfig = (siteId: SiteId, presetId: string) => ({
    siteId,
    editUrl: `https://${siteId}.example/resume`,
    presetId,
    enabledSections: ['profile' as const],
    fieldMappings: { name: 'Name' },
  });

  return {
    schemaVersion: 1,
    updatedAt: 1,
    variants: [baseVariant, alternativeVariant],
    presets,
    activePresetId: 'preset-alternative',
    sites: {
      jobkorea: siteConfig('jobkorea', 'preset-base'),
      saramin: siteConfig('saramin', 'preset-base'),
      catch: siteConfig('catch', 'preset-base'),
      remember: siteConfig('remember', 'preset-base'),
      wanted: siteConfig('wanted', 'preset-alternative'),
    },
    extensionId: 'synthetic-extension-id',
    syncHistory: [],
    sourceDocuments: [{ sourceRef, rawMarkdown: 'Synthetic source document' }],
    importReview: { duplicateCandidates: [], conflicts: [], sourceOrder: [sourceRef] },
  };
}

beforeEach(async () => clearWorkspace());
afterEach(async () => clearWorkspace());

describe('resume workspace IndexedDB repository', () => {
  it('preserves alternatives and per-site mappings after closing and reopening the database', async () => {
    const workspace = makeWorkspace();
    await saveWorkspace(workspace, 0);

    const loadedWorkspace = await loadWorkspace();

    expect(loadedWorkspace).toEqual(workspace);
    expect(loadedWorkspace?.activePresetId).toBe('preset-alternative');
    expect(loadedWorkspace?.sites.wanted.presetId).toBe('preset-alternative');
  });

  it('rejects an older cross-tab snapshot instead of replacing a newer workspace', async () => {
    const original = makeWorkspace();
    await saveWorkspace(original, 0);
    const latest = {
      ...original,
      updatedAt: original.updatedAt + 1,
      variants: original.variants.map((variant) => variant.id === 'profile-base'
        ? { ...variant, entries: variant.entries.map((entry) => ({ ...entry, fields: entry.fields.map((field) => ({ ...field, value: 'Latest saved value' })) })) }
        : variant),
    };
    await saveWorkspace(latest, original.updatedAt);

    await expect(saveWorkspace(original, original.updatedAt)).rejects.toThrow(/다른 AutoResume 탭/);
    expect(await loadWorkspace()).toEqual(latest);
  });
});
