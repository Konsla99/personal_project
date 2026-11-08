import { cp, mkdir, rm } from 'node:fs/promises';
import { dirname, relative, resolve, sep } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const projectRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const distRoot = resolve(projectRoot, 'dist');
const webRoot = resolve(projectRoot, 'launcher/AutoResume.Launcher/wwwroot');
const outputRoot = resolve(distRoot, 'launcher');
const webAssets = resolve(distRoot, 'assets');
const projectFile = resolve(projectRoot, 'launcher/AutoResume.Launcher/AutoResume.Launcher.csproj');

function assertInsideProject(path, description) {
  const relativePath = relative(projectRoot, path);
  if (!relativePath || relativePath === '..' || relativePath.startsWith(`..${sep}`) || resolve(path) !== path) {
    throw new Error(`Refusing to clean an unexpected ${description} path.`);
  }
}

assertInsideProject(webRoot, 'wwwroot');
assertInsideProject(outputRoot, 'launcher output');

const webIndex = resolve(distRoot, 'index.html');
if (!await exists(webIndex) || !await exists(webAssets)) {
  throw new Error('Run npm run build:web before packaging the launcher.');
}

await rm(webRoot, { recursive: true, force: true });
await mkdir(webRoot, { recursive: true });
await cp(webIndex, resolve(webRoot, 'index.html'));
await cp(webAssets, resolve(webRoot, 'assets'), { recursive: true });

await rm(outputRoot, { recursive: true, force: true });
const result = spawnSync('dotnet', [
  'publish', projectFile,
  '--configuration', 'Release',
  '--runtime', 'win-x64',
  '--self-contained', 'true',
  '--output', outputRoot,
  '-p:PublishSingleFile=true',
  '-p:DebugType=None',
  '-p:DebugSymbols=false',
], { cwd: projectRoot, stdio: 'inherit', windowsHide: true });

if (result.error) throw result.error;
if (result.status !== 0) process.exitCode = result.status ?? 1;
else process.stdout.write(`Packaged launcher: ${relative(projectRoot, resolve(outputRoot, 'AutoResume.exe'))}\n`);

async function exists(path) {
  try {
    await import('node:fs/promises').then(({ access }) => access(path));
    return true;
  } catch {
    return false;
  }
}
