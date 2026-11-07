globalThis.AutoResumeSiteAdapters ??= {};
globalThis.AutoResumeSiteAdapters.saramin = {
  policy: 'user-directed',
  findEditorRoot(document) {
    return globalThis.AutoResumeCommon?.findResumeEditorRoot(document) ?? null;
  },
  matchesPage(href) {
    const url = new URL(href);
    return url.hostname === 'www.saramin.co.kr' && /\/zf_user\/member\/resume-manage\/edit\/?$/i.test(url.pathname);
  },
};
