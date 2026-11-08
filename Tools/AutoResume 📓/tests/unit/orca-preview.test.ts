import { describe, expect, it } from 'vitest';
import { buildOrcaTabArguments, buildOrcaTabSwitchArguments, findAutoResumeBrowserPage, isAutoResumePage, resolveOrcaWorktreeSelector } from '../../scripts/dev-orca.mjs';

describe('Orca browser preview', () => {
  it('opens the canonical localhost URL in the AutoResume worktree', () => {
    expect(buildOrcaTabArguments('http://localhost:4173', 'id:resume-repo::D:\\personal_project')).toEqual([
      'tab', 'create', '--url', 'http://localhost:4173', '--worktree', 'id:resume-repo::D:\\personal_project', '--json',
    ]);
  });

  it('focuses the target Orca tab so it appears in the browser pane', () => {
    expect(buildOrcaTabSwitchArguments('page-1', 'id:resume-repo::D:\\personal_project')).toEqual([
      'tab', 'switch', '--page', 'page-1', '--worktree', 'id:resume-repo::D:\\personal_project', '--focus', '--json',
    ]);
  });

  it('reuses the AutoResume page instead of creating a duplicate tab', () => {
    expect(findAutoResumeBrowserPage([
      { browserPageId: 'other', url: 'http://localhost:4173/other' },
      { browserPageId: 'auto-resume', url: 'http://localhost:4173/' },
    ])).toBe('auto-resume');
    expect(findAutoResumeBrowserPage([])).toBeNull();
  });

  it('selects the Orca project setup that matches this folder', () => {
    expect(resolveOrcaWorktreeSelector({ result: { setups: [
      { id: 'other-repo', path: 'D:\\other' },
      { id: 'resume-setup', repoId: 'resume-repo', path: 'D:\\personal_project\\Tools\\AutoResume 📓' },
    ] } }, 'D:\\personal_project\\Tools\\AutoResume 📓', 'D:\\personal_project')).toBe('id:resume-repo::D:\\personal_project');
    expect(resolveOrcaWorktreeSelector({ result: { setups: [] } }, 'D:\\personal_project\\Tools\\AutoResume 📓', 'D:\\personal_project')).toBe('current');
  });

  it('recognizes the local AutoResume page before reusing a running server', () => {
    expect(isAutoResumePage(200, '<title>AutoResume 📓</title>')).toBe(true);
    expect(isAutoResumePage(200, '<title>Other app</title>')).toBe(false);
    expect(isAutoResumePage(503, '<title>AutoResume 📓</title>')).toBe(false);
  });
});
