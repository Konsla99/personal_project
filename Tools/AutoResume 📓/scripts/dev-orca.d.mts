export function buildOrcaTabArguments(url?: string, worktreeSelector?: string): string[];
export function buildOrcaTabSwitchArguments(browserPageId: string, worktreeSelector?: string): string[];
export function findAutoResumeBrowserPage(tabs: Array<{ browserPageId?: string; url?: string }>): string | null;
export function resolveOrcaWorktreeSelector(setupResponse: { result?: { setups?: Array<{ id?: string; repoId?: string; path?: string }> } }, projectPath: string, gitRootPath: string): string;
export function isAutoResumePage(statusCode: number, html: string): boolean;
