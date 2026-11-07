import 'fake-indexeddb/auto';
import { File as NodeFile } from 'node:buffer';
import { act } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import BackupControls from '../../src/features/backup/BackupControls';
import { clearWorkspace, loadWorkspace, saveWorkspace } from '../../src/features/profile/repository';
import type { ResumeWorkspace, SiteId } from '../../src/features/profile/model';

const sourceRef = {
  sourceLabel: 'Synthetic backup fixture',
  fileName: 'backup-fixture.md',
  headingPath: ['Resume', 'Profile'],
  modifiedAt: 1,
};

function backupFixture(): ResumeWorkspace {
  const variant = {
    id: 'profile-variant',
    sectionId: 'profile' as const,
    label: 'Profile',
    entries: [{
      id: 'profile-entry',
      title: 'Profile',
      fields: [{ id: 'name-field', key: 'name' as const, label: 'Name', value: 'Synthetic Candidate', sourceRefs: [sourceRef] }],
      rawMarkdown: 'Synthetic profile fixture',
      sourceRefs: [sourceRef],
    }],
    sourceRefs: [sourceRef],
    origin: 'user' as const,
  };
  const siteConfig = (siteId: SiteId) => ({
    siteId,
    editUrl: `https://${siteId}.example/resume`,
    presetId: 'profile-preset',
    enabledSections: ['profile' as const],
    fieldMappings: { name: 'Name' },
    fieldOccurrences: {},
  });
  return {
    schemaVersion: 1,
    updatedAt: 1,
    variants: [variant],
    presets: [{ id: 'profile-preset', name: 'Synthetic backup', sectionVariantIds: { profile: variant.id } }],
    activePresetId: 'profile-preset',
    sites: {
      jobkorea: siteConfig('jobkorea'),
      saramin: siteConfig('saramin'),
      catch: siteConfig('catch'),
      remember: siteConfig('remember'),
      wanted: siteConfig('wanted'),
    },
    extensionId: '',
    syncHistory: [],
    sourceDocuments: [{ sourceRef, rawMarkdown: 'Synthetic source fixture' }],
    importReview: { duplicateCandidates: [], conflicts: [], sourceOrder: [sourceRef] },
  };
}

describe('backup controls with empty browser storage', () => {
  let container: HTMLDivElement;
  let root: Root;

  beforeEach(async () => {
    await clearWorkspace();
    vi.stubGlobal('File', NodeFile);
    vi.stubGlobal('IS_REACT_ACT_ENVIRONMENT', true);
    container = document.createElement('div');
    document.body.append(container);
    root = createRoot(container);
  });

  afterEach(async () => {
    await act(async () => root.unmount());
    await clearWorkspace();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    container.remove();
  });

  it('restores a valid JSON backup without asking to replace a workspace that does not exist', async () => {
    const workspace = backupFixture();
    const onReplace = vi.fn(async (imported: ResumeWorkspace) => saveWorkspace(imported, 0));
    await act(async () => root.render(<BackupControls workspace={null} onReplace={onReplace} />));

    const input = container.querySelector<HTMLInputElement>('input[type="file"][accept="application/json,.json"]');
    expect(input).not.toBeNull();
    if (!input) return;
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const file = new NodeFile([JSON.stringify(workspace)], 'autoresume-backup.json', { type: 'application/json' });
    Object.defineProperty(input, 'files', { configurable: true, value: [file] });
    await act(async () => {
      input.dispatchEvent(new Event('change', { bubbles: true }));
      await vi.waitFor(() => expect(onReplace).toHaveBeenCalledTimes(1), { timeout: 2000 });
    });

    expect(confirm).not.toHaveBeenCalled();
    const restored = await loadWorkspace();
    expect(restored?.activePresetId).toBe(workspace.activePresetId);
    expect(restored?.presets).toEqual(workspace.presets);
    expect(restored?.sites).toEqual(workspace.sites);
  });

  it('keeps the existing workspace when the selected backup is invalid JSON', async () => {
    const workspace = backupFixture();
    await saveWorkspace(workspace, 0);
    const onReplace = vi.fn();
    await act(async () => root.render(<BackupControls workspace={workspace} onReplace={onReplace} />));

    const input = container.querySelector<HTMLInputElement>('input[type="file"][accept="application/json,.json"]');
    expect(input).not.toBeNull();
    if (!input) return;
    const file = new NodeFile(['{ invalid json'], 'invalid-backup.json', { type: 'application/json' });
    const changeObserved = vi.fn();
    input.addEventListener('change', changeObserved);
    expect(await file.text()).toBe('{ invalid json');
    Object.defineProperty(input, 'files', { configurable: true, value: [file] });
    await act(async () => {
      input.dispatchEvent(new Event('change', { bubbles: true }));
    });
    expect(changeObserved).toHaveBeenCalledTimes(1);
    await vi.waitFor(() => expect(container.textContent).toContain('기존 데이터는 유지됩니다.'), { timeout: 2000 });

    expect(onReplace).not.toHaveBeenCalled();
    expect((await loadWorkspace())?.activePresetId).toBe(workspace.activePresetId);
  });
});
