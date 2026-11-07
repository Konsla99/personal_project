globalThis.AutoResumeSiteAdapters ??= {};
globalThis.AutoResumeSiteAdapters.jobkorea = {
  policy: 'user-directed',
  findEditorRoot(document) {
    return globalThis.AutoResumeCommon?.findResumeEditorRoot(document) ?? null;
  },
  matchesPage(href) {
    const url = new URL(href);
    return url.hostname === 'www.jobkorea.co.kr' && /\/User\/Resume\/Edit/i.test(url.pathname);
  },
};
