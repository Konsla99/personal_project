globalThis.AutoResumeSiteAdapters ??= {};
globalThis.AutoResumeSiteAdapters.remember = {
  policy: 'user-directed',
  findEditorRoot(document) {
    return globalThis.AutoResumeCommon?.findResumeEditorRoot(document) ?? null;
  },
  matchesPage(href) {
    const url = new URL(href);
    if (url.hostname !== 'profile.rememberapp.co.kr' || url.protocol !== 'https:' || !/^\/$/.test(url.pathname)) return false;
    return globalThis.AutoResumeCommon?.findResumeEditorRoot(document) !== null;
  },
};
