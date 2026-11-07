import { describe, expect, it } from 'vitest';
import { shouldAutoImportLocalSources } from '../../src/features/import/local-source-import';

describe('local source auto-import origin', () => {
  it.each([
    { hostname: 'localhost', port: '4173', expected: true },
    { hostname: '127.0.0.1', port: '4173', expected: true },
    { hostname: 'localhost', port: '5173', expected: false },
    { hostname: 'resume.example', port: '4173', expected: false },
  ])('returns $expected for $hostname:$port', ({ hostname, port, expected }) => {
    expect(shouldAutoImportLocalSources(hostname, port)).toBe(expected);
  });
});
