globalThis.AutoResumeSiteAdapters ??= {};
globalThis.AutoResumeSiteAdapters.catch = {
  policy: 'user-directed',
  findEditorRoot(document) {
    return globalThis.AutoResumeCommon?.findResumeEditorRoot(document) ?? null;
  },
  matchesPage(href) {
    const url = new URL(href);
    return url.hostname === 'www.catch.co.kr' && /\/Member\/Resume\//i.test(url.pathname);
  },
};
