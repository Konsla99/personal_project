let inspectedEditor = null;

chrome.runtime.onMessage.addListener((request, sender, sendResponse) => {
  if (request?.type !== 'autoresume.sync') return false;
  const adapter = globalThis.AutoResumeSiteAdapters?.[request.siteId];
  const common = globalThis.AutoResumeCommon;
  let result;
  if (request.mode === 'apply') {
    const currentRoot = adapter?.findEditorRoot?.(document);
    const sameInspection = inspectedEditor && inspectedEditor.inspectionId === request.inspectionId &&
      inspectedEditor.url === location.href && inspectedEditor.root === currentRoot &&
      inspectedEditor.fingerprint === common?.editorFingerprint?.(currentRoot);
    inspectedEditor = null;
    result = sameInspection
      ? common?.run(request, adapter)
      : { status: 'manual-step', fieldResults: [], message: '검사한 이력서 화면이나 입력값이 바뀌었습니다. 다시 확인한 뒤 적용하세요.' };
  } else {
    inspectedEditor = null;
    result = common?.run(request, adapter);
    if (request.mode === 'inspect' && request.inspectionId && result?.status === 'ready') {
      const root = adapter?.findEditorRoot?.(document);
      const fingerprint = common?.editorFingerprint?.(root);
      if (root && fingerprint) inspectedEditor = { inspectionId: request.inspectionId, url: location.href, root, fingerprint };
    }
  }
  result ??= {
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
