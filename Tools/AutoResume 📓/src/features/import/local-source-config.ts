import { readFileSync } from 'node:fs';
import { dirname, extname, isAbsolute, resolve } from 'node:path';

export interface LocalResumeSource {
  sourceLabel: string;
  filePath: string;
}

export interface LocalSourceConfig {
  sources: LocalResumeSource[];
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

export function loadLocalSourceConfig(configPath = resolve(process.cwd(), 'autoresume.local.json')): LocalSourceConfig {
  let parsed: unknown;
  try {
    parsed = JSON.parse(readFileSync(configPath, 'utf8').replace(/^\uFEFF/, ''));
  } catch {
    return { sources: [] };
  }

  if (!isRecord(parsed) || !Array.isArray(parsed.sources)) return { sources: [] };
  const configDirectory = dirname(configPath);
  const sources = parsed.sources.flatMap((value): LocalResumeSource[] => {
    if (!isRecord(value) || typeof value.sourceLabel !== 'string' || typeof value.filePath !== 'string') return [];
    const sourceLabel = value.sourceLabel.trim();
    const rawPath = value.filePath.trim();
    if (!sourceLabel || sourceLabel.length > 120 || !rawPath || rawPath.includes('\0') || extname(rawPath).toLowerCase() !== '.md') return [];
    return [{ sourceLabel, filePath: isAbsolute(rawPath) ? rawPath : resolve(configDirectory, rawPath) }];
  });

  return { sources };
}
