import { describe, expect, it } from 'vitest';
import { createDefaultSiteConfigs, SITE_CATALOG, applyDefaultSiteUrlOverrides } from '../../src/features/sites/catalog';

describe('default resume site URLs', () => {
  it('uses generic site entry URLs without user-specific resume identifiers', () => {
    const urls = SITE_CATALOG.map((site) => new URL(site.defaultUrl));

    expect(urls).toHaveLength(5);
    expect(urls.every((url) => url.pathname === '/' && !url.search && !url.hash)).toBe(true);
  });

  it('fills generic saved URLs from validated local defaults and preserves user edits', () => {
    const defaults = createDefaultSiteConfigs('preset-1', ['profile']);
    const savedSites = {
      ...defaults,
      jobkorea: { ...defaults.jobkorea, editUrl: 'https://www.jobkorea.co.kr/custom-saved-path' },
    };
    const updated = applyDefaultSiteUrlOverrides(savedSites, {
      jobkorea: 'https://www.jobkorea.co.kr/private-edit-link',
      saramin: 'https://www.saramin.co.kr/private-edit-link',
      catch: 'https://wrong.example/private-edit-link',
    });

    expect(updated.jobkorea.editUrl).toBe('https://www.jobkorea.co.kr/custom-saved-path');
    expect(updated.saramin.editUrl).toBe('https://www.saramin.co.kr/private-edit-link');
    expect(updated.catch.editUrl).toBe('https://www.catch.co.kr/');
    expect(updated.remember.editUrl).toBe('https://profile.rememberapp.co.kr/');
  });
});
