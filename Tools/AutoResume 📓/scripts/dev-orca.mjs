import { spawn, spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const projectRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const appUrl = 'http://localhost:4173';
const viteEntrypoint = resolve(projectRoot, 'node_modules/vite/bin/vite.js');

export function buildOrcaTabArguments(url = appUrl, worktreeSelector = 'current') {
  return ['tab', 'create', '--url', url, '--worktree', worktreeSelector, '--json'];
}

export function buildOrcaTabSwitchArguments(browserPageId, worktreeSelector = 'current') {
  return ['tab', 'switch', '--page', browserPageId, '--worktree', worktreeSelector, '--focus', '--json'];
}

export function findAutoResumeBrowserPage(tabs) {
  return tabs.find((tab) => tab.url === `${appUrl}/` && typeof tab.browserPageId === 'string')?.browserPageId ?? null;
}

export function resolveOrcaWorktreeSelector(setupResponse, projectPath, gitRootPath) {
  const setups = setupResponse?.result?.setups ?? [];
  const targetPath = resolve(projectPath).toLowerCase();
  const matches = setups.filter((setup) => typeof setup.path === 'string' && resolve(setup.path).toLowerCase() === targetPath);
  if (matches.length > 1) throw new Error(`Orca에 ${projectPath} 경로의 프로젝트 설정이 둘 이상 있습니다.`);
  if (matches.length === 0) return 'current';
  const setup = matches[0];
  const repoId = setup.repoId || setup.id;
  if (!repoId || !gitRootPath) return 'current';
  return `id:${repoId}::${gitRootPath}`;
}

export function isAutoResumePage(statusCode, html) {
  return statusCode === 200 && /<title[^>]*>\s*AutoResume\b/i.test(html);
}

async function readExistingServer() {
  try {
    const response = await fetch(appUrl, { signal: AbortSignal.timeout(1000) });
    return { isAutoResume: isAutoResumePage(response.status, await response.text()), statusCode: response.status };
  } catch {
    return { isAutoResume: false, statusCode: 0 };
  }
}

async function waitForServer(server, attempts = 60) {
  for (let attempt = 0; attempt < attempts; attempt += 1) {
    if (server.exitCode !== null) throw new Error(`Vite 종료 코드 ${server.exitCode}`);
    const result = await readExistingServer();
    if (result.isAutoResume) return;
    if (result.statusCode !== 0 && result.statusCode !== 503) {
      throw new Error(`localhost:4173에서 AutoResume 앱을 확인하지 못했습니다 (HTTP ${result.statusCode}).`);
    }
    await new Promise((resolveDelay) => setTimeout(resolveDelay, 250));
  }
  throw new Error('Vite가 제한 시간 안에 localhost:4173에서 준비되지 않았습니다.');
}

function runOrcaJson(args, purpose) {
  const result = spawnSync('orca', args, {
    cwd: projectRoot,
    encoding: 'utf8',
    windowsHide: true,
  });
  if (result.error) throw new Error(`Orca ${purpose} 명령을 실행하지 못했습니다: ${result.error.message}`);
  let response;
  try {
    response = JSON.parse(result.stdout || '{}');
  } catch {
    throw new Error(result.stderr?.trim() || result.stdout?.trim() || `Orca ${purpose} 응답을 읽지 못했습니다.`);
  }
  if (result.status !== 0 || response.ok === false) {
    throw new Error(response.error?.message || response.error?.code || result.stderr?.trim() || result.stdout?.trim() || `Orca ${purpose} 명령이 종료 코드 ${result.status}를 반환했습니다.`);
  }
  return response;
}

function openOrcaTab() {
  const setupResponse = runOrcaJson(['project', 'setups', '--json'], '프로젝트 조회');

  const gitRootResult = spawnSync('git', ['rev-parse', '--show-toplevel'], {
    cwd: projectRoot,
    encoding: 'utf8',
    windowsHide: true,
  });
  const gitRootPath = gitRootResult.status === 0 ? gitRootResult.stdout.trim() : '';
  const worktreeSelector = resolveOrcaWorktreeSelector(setupResponse, projectRoot, gitRootPath);
  const tabsResponse = runOrcaJson(['tab', 'list', '--worktree', worktreeSelector, '--json'], '브라우저 탭 조회');
  let browserPageId = findAutoResumeBrowserPage(tabsResponse.result?.tabs ?? []);
  const reusedTab = browserPageId !== null;
  if (!browserPageId) {
    const tabResponse = runOrcaJson(buildOrcaTabArguments(appUrl, worktreeSelector), '브라우저 탭 생성');
    browserPageId = tabResponse.result?.browserPageId ?? null;
  }
  if (!browserPageId) throw new Error('Orca Browser가 새 탭 ID를 반환하지 않았습니다.');

  runOrcaJson(buildOrcaTabSwitchArguments(browserPageId, worktreeSelector), '브라우저 탭 표시');
  process.stdout.write(`${reusedTab ? '기존' : '새'} AutoResume 탭을 Orca Browser에 표시했습니다.\n`);
}

async function main() {
  if (!existsSync(viteEntrypoint)) throw new Error('Vite 의존성이 없습니다. 프로젝트 루트에서 npm ci를 먼저 실행하세요.');
  let server;
  let ownsServer = false;
  try {
    const existing = await readExistingServer();
    if (existing.isAutoResume) {
      process.stdout.write('기존 AutoResume 미리보기 서버를 사용합니다.\n');
    } else {
      if (existing.statusCode !== 0) throw new Error('localhost:4173이 다른 서비스에서 사용 중입니다. 해당 서비스를 종료한 뒤 다시 실행하세요.');
      server = spawn(process.execPath, [viteEntrypoint, '--host', 'localhost', '--port', '4173', '--strictPort'], {
        cwd: projectRoot,
        stdio: 'inherit',
        windowsHide: true,
      });
      ownsServer = true;
      await waitForServer(server);
    }

    openOrcaTab();
    process.stdout.write(`${appUrl} 미리보기를 유지합니다. UI 수정 결과는 Orca Browser 탭에서 확인하세요.\n`);
  } catch (error) {
    if (ownsServer && server?.exitCode === null) server.kill();
    throw error;
  }

  if (!ownsServer || !server) return;
  const stopServer = () => {
    if (server && server.exitCode === null) server.kill();
  };
  process.once('SIGINT', stopServer);
  process.once('SIGTERM', stopServer);
  server.once('exit', (code) => {
    if (code !== 0 && code !== null) process.exitCode = code;
  });
  await new Promise((resolveExit) => server.once('exit', resolveExit));
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().catch((error) => {
    process.stderr.write(`${error instanceof Error ? error.message : String(error)}\n`);
    process.exitCode = 1;
  });
}
