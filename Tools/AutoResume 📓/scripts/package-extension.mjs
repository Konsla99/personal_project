import { mkdir, readdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, join, relative, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { zipSync } from 'fflate';

const projectRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const extensionRoot = join(projectRoot, 'extension');
const outputDirectory = join(projectRoot, 'dist');

async function collectFiles(directory) {
  const entries = {};

  for (const item of await readdir(directory, { withFileTypes: true })) {
    const absolutePath = join(directory, item.name);

    if (item.isDirectory()) {
      Object.assign(entries, await collectFiles(absolutePath));
      continue;
    }

    const archivePath = relative(extensionRoot, absolutePath).split(sep).join('/');
    entries[archivePath] = new Uint8Array(await readFile(absolutePath));
  }

  return entries;
}

await mkdir(outputDirectory, { recursive: true });
const archive = zipSync(await collectFiles(extensionRoot), { level: 6 });
const archivePath = join(outputDirectory, 'autoresume-extension.zip');
await writeFile(archivePath, archive);
console.log(`Packaged extension: ${relative(projectRoot, archivePath)}`);
