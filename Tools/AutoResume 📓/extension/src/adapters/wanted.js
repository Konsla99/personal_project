globalThis.AutoResumeSiteAdapters ??= {};
globalThis.AutoResumeSiteAdapters.wanted = {
  policy: 'permission-required',
  matchesPage() { return false; },
};
