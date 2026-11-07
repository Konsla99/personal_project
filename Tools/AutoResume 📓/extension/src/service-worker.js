import { allowedSiteUrl, POLICY_STATUS } from './policy-registry.js';

const APP_ORIGINS = new Set(['http://localhost:4173', 'http://127.0.0.1:4173']);
const MAX_FIELDS = 500;
const inspectionSessions = new Map();

function resultFor(request, status, message, fieldResults = [], tabId, inspectionId) {
  return {
    type: 'autoresume.result',
    requestId: request?.requestId ?? 'invalid-request',
    siteId: request?.siteId ?? 'jobkorea',
    status,
    fieldResults,
    message,
    ...(tabId === undefined ? {} : { tabId }),
    ...(inspectionId === undefined ? {} : { inspectionId }),
    completedAt: Date.now(),
  };
}

function requestFingerprint(request) {
  return JSON.stringify({ siteId: request.siteId, editUrl: request.editUrl, sections: request.sections });
}

function createInspectionId() {
  return globalThis.crypto?.randomUUID?.() ?? `inspect-${Date.now()}-${Math.random().toString(36).slice(2)}`;
}

chrome.tabs.onUpdated?.addListener((tabId, changeInfo) => {
  if (changeInfo.status === 'loading' || changeInfo.url) inspectionSessions.delete(tabId);
});
chrome.tabs.onRemoved?.addListener((tabId) => inspectionSessions.delete(tabId));

function countFields(sections) {
  if (!Array.isArray(sections)) return 0;
  return sections.reduce((total, section) => total + (Array.isArray(section.entries)
    ? section.entries.reduce((entryTotal, entry) => entryTotal + (Array.isArray(entry.fields) ? entry.fields.length : 0), 0)
    : 0), 0);
}

function waitUntilComplete(tabId, timeoutMs = 25_000) {
  return new Promise((resolve, reject) => {
    let timer;
    const cleanup = () => {
      clearTimeout(timer);
      chrome.tabs.onUpdated.removeListener(onUpdated);
    };
    const onUpdated = (updatedTabId, changeInfo, tab) => {
      if (updatedTabId !== tabId || changeInfo.status !== 'complete') return;
      cleanup();
      resolve(tab);
    };
    chrome.tabs.onUpdated.addListener(onUpdated);
    timer = setTimeout(() => {
      cleanup();
      reject(new Error('대상 사이트 페이지가 시간 안에 열리지 않았습니다.'));
    }, timeoutMs);
    chrome.tabs.get(tabId, (tab) => {
      if (chrome.runtime.lastError) {
        cleanup();
        reject(new Error(chrome.runtime.lastError.message));
      } else if (tab?.status === 'complete') {
        cleanup();
        resolve(tab);
      }
    });
  });
}

function sendToContent(tabId, request, retries = 12) {
  return new Promise((resolve, reject) => {
    let attempt = 0;
    const send = () => {
      chrome.tabs.sendMessage(tabId, request, (response) => {
        const error = chrome.runtime.lastError;
        if (error) {
          attempt += 1;
          if (attempt < retries) {
            setTimeout(send, 400);
            return;
          }
          reject(new Error(error.message || '사이트 어댑터에 연결하지 못했습니다.'));
          return;
        }
        if (!response || response.type !== 'autoresume.content-result' || response.requestId !== request.requestId) {
          reject(new Error('사이트 어댑터에서 올바른 응답을 받지 못했습니다.'));
          return;
        }
        resolve(response);
      });
    };
    send();
  });
}

function trustedSender(sender) {
  try {
    return APP_ORIGINS.has(new URL(sender.url ?? '').origin);
  } catch {
    return false;
  }
}

async function handleRequest(request) {
  if (!request || request.type !== 'autoresume.sync' || typeof request.requestId !== 'string') {
    return resultFor(request, 'validation-error', '동기화 요청 형식이 올바르지 않습니다.');
  }
  if (!Object.hasOwn(POLICY_STATUS, request.siteId)) return resultFor(request, 'validation-error', '등록되지 않은 사이트입니다.');
  if (POLICY_STATUS[request.siteId] === 'permission-required') {
    return resultFor(request, 'policy-blocked', '원티드는 사전 서면 허가가 확인되기 전까지 페이지를 열거나 읽고 쓰지 않습니다. 로컬 매핑 미리보기와 복사를 이용하세요.');
  }
  if (request.mode !== 'inspect' && request.mode !== 'apply') return resultFor(request, 'validation-error', '지원하지 않는 동기화 방식입니다.');
  if (!allowedSiteUrl(request.siteId, request.editUrl)) return resultFor(request, 'validation-error', '등록된 사이트의 HTTPS 편집 링크만 사용할 수 있습니다.');
  const fieldCount = countFields(request.sections);
  if (fieldCount === 0 || fieldCount > MAX_FIELDS) return resultFor(request, 'validation-error', '입력 항목 수가 올바르지 않습니다. 1~500개 사이여야 합니다.');

  try {
    let tab;
    let contentRequest = request;
    let inspectionId;
    if (request.mode === 'inspect') {
      inspectionId = createInspectionId();
      contentRequest = { ...request, inspectionId };
      tab = await chrome.tabs.create({ url: request.editUrl, active: true });
      if (!Number.isInteger(tab.id)) throw new Error('사이트 탭을 만들지 못했습니다.');
      tab = await waitUntilComplete(tab.id);
    } else {
      if (!Number.isInteger(request.tabId)) return resultFor(request, 'validation-error', '먼저 사이트 화면을 확인해 주세요.');
      const session = inspectionSessions.get(request.tabId);
      if (!session || !request.inspectionId || session.inspectionId !== request.inspectionId ||
        session.siteId !== request.siteId || session.editUrl !== request.editUrl ||
        session.requestFingerprint !== requestFingerprint(request)) {
        return resultFor(request, 'validation-error', '검사한 내용과 적용 요청이 다릅니다. 대상 이력서를 다시 확인해 주세요.');
      }
      tab = await chrome.tabs.get(request.tabId);
      if (!tab?.url || tab.url !== session.tabUrl) {
        inspectionSessions.delete(request.tabId);
        return resultFor(request, 'manual-step', '검사 후 대상 탭이 다른 페이지나 이력서로 이동했습니다. 다시 확인해 주세요.', [], tab?.id);
      }
    }

    if (!tab?.id || !allowedSiteUrl(request.siteId, tab.url ?? '')) {
      return resultFor(request, 'manual-step', '사이트가 로그인 또는 추가 인증 화면으로 이동했습니다. 지원되는 본인 이력서 편집 링크에서 다시 확인하세요.', [], tab?.id);
    }

    const contentResult = await sendToContent(tab.id, contentRequest);
    if (request.mode === 'inspect') {
      if (contentResult.status === 'ready' && inspectionId) {
        inspectionSessions.set(tab.id, {
          inspectionId,
          siteId: request.siteId,
          editUrl: request.editUrl,
          tabUrl: tab.url,
          requestFingerprint: requestFingerprint(request),
        });
      }
      return resultFor(request, contentResult.status, contentResult.message, contentResult.fieldResults ?? [], tab.id,
        contentResult.status === 'ready' ? inspectionId : undefined);
    }
    inspectionSessions.delete(tab.id);
    return resultFor(request, contentResult.status, contentResult.message, contentResult.fieldResults ?? [], tab.id);
  } catch (error) {
    return resultFor(request, 'failed', error instanceof Error ? error.message : '사이트 연결 중 오류가 발생했습니다.');
  }
}

chrome.runtime.onMessageExternal.addListener((message, sender, sendResponse) => {
  if (!trustedSender(sender)) {
    sendResponse(resultFor(message, 'validation-error', 'AutoResume 로컬 앱에서 보낸 요청만 허용합니다.'));
    return false;
  }

  handleRequest(message).then(sendResponse).catch((error) => {
    sendResponse(resultFor(message, 'failed', error instanceof Error ? error.message : '확장 프로그램에서 오류가 발생했습니다.'));
  });
  return true;
});
