chrome.runtime.onMessage.addListener((request, sender, sendResponse) => {
  if (request?.type !== 'autoresume.sync') return false;
  const adapter = globalThis.AutoResumeSiteAdapters?.[request.siteId];
  const result = globalThis.AutoResumeCommon?.run(request, adapter) ?? {
    status: 'unsupported',
    fieldResults: [],
    message: '사이트 어댑터를 불러오지 못했습니다.',
  };
  sendResponse({
    type: 'autoresume.content-result',
    requestId: request.requestId,
    siteId: request.siteId,
    ...result,
  });
  return false;
});
