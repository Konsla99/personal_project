import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { loadLocalSourceConfig } from '../../src/features/import/local-source-config';

const temporaryDirectories: string[] = [];

function makeConfig(contents: string) {
  const directory = mkdtempSync(join(tmpdir(), 'autoresume-config-'));
  temporaryDirectories.push(directory);
  const configPath = join(directory, 'autoresume.local.json');
  writeFileSync(configPath, contents, 'utf8');
  return { directory, configPath };
}

afterEach(() => {
  for (const directory of temporaryDirectories.splice(0)) rmSync(directory, { recursive: true, force: true });
});

describe('local resume source configuration', () => {
  it('loads Markdown sources and resolves relative paths beside the config', () => {
    const { directory, configPath } = makeConfig(JSON.stringify({ sources: [
      { sourceLabel: 'Primary', filePath: 'input/portfolio.md' },
      { sourceLabel: 'Secondary', filePath: 'D:\\private\\resume.md' },
    ] }));

    expect(loadLocalSourceConfig(configPath)).toEqual({
      sources: [
        { sourceLabel: 'Primary', filePath: resolve(directory, 'input/portfolio.md') },
        { sourceLabel: 'Secondary', filePath: 'D:\\private\\resume.md' },
      ],
    });
  });

  it('returns an empty source list for missing or malformed local config', () => {
    const { configPath } = makeConfig('{not-json');

    expect(loadLocalSourceConfig(join(tmpdir(), 'autoresume-config-that-does-not-exist.json'))).toEqual({ sources: [] });
    expect(loadLocalSourceConfig(configPath)).toEqual({ sources: [] });
  });

  it('drops entries that have no label, no path, or are not Markdown files', () => {
    const { configPath } = makeConfig(JSON.stringify({ sources: [
      { sourceLabel: '', filePath: 'empty-label.md' },
      { sourceLabel: 'No path' },
      { sourceLabel: 'Not Markdown', filePath: 'secrets.json' },
      { sourceLabel: 'Valid', filePath: 'resume.MD' },
    ] }));

    expect(loadLocalSourceConfig(configPath).sources).toHaveLength(1);
    expect(loadLocalSourceConfig(configPath).sources[0]?.sourceLabel).toBe('Valid');
  });
});
