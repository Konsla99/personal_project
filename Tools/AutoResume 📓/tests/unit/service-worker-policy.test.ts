import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

type ExternalMessageListener = (message: unknown, sender: { url?: string }, sendResponse: (response: unknown) => void) => boolean;
type ResponseCallback = (response: unknown) => void;

describe('extension service worker request boundary', () => {
  let listener: ExternalMessageListener | undefined;
  let tabsCreate: ReturnType<typeof vi.fn>;
  let tabsSendMessage: ReturnType<typeof vi.fn>;
  let sendResponse: ReturnType<typeof vi.fn<ResponseCallback>>;
  let activeTab: { id: number; url: string; status: string };

  beforeEach(async () => {
    vi.resetModules();
    listener = undefined;
    activeTab = { id: 1, url: 'https://www.jobkorea.co.kr/', status: 'complete' };
    tabsCreate = vi.fn(async ({ url }: { url: string }) => {
      activeTab = { id: 1, url, status: 'complete' };
      return activeTab;
    });
    const tabsGet = vi.fn((tabId: number, callback?: (tab: typeof activeTab | undefined) => void) => {
      const tab = activeTab.id === tabId ? activeTab : undefined;
      callback?.(tab);
      return Promise.resolve(tab);
    });
    tabsSendMessage = vi.fn((_tabId: number, request: Record<string, unknown>, callback: (response: unknown) => void) => {
      callback({
        type: 'autoresume.content-result',
        requestId: request.requestId,
        siteId: request.siteId,
        status: 'ready',
        fieldResults: [],
        message: 'Synthetic editor inspected.',
      });
    });
    sendResponse = vi.fn<ResponseCallback>();
    vi.stubGlobal('chrome', {
      runtime: {
        onMessageExternal: {
          addListener(callback: ExternalMessageListener) { listener = callback; },
        },
        get lastError() { return undefined; },
      },
      tabs: {
        create: tabsCreate,
        get: tabsGet,
        sendMessage: tabsSendMessage,
        onUpdated: { addListener: vi.fn(), removeListener: vi.fn() },
      },
    });
    // @ts-expect-error The JavaScript service worker intentionally has no TypeScript declaration.
    await import('../../extension/src/service-worker.js');
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.resetModules();
  });

  it('rejects an untrusted sender without opening a site tab', () => {
    const returnValue = listener?.({ type: 'autoresume.sync', requestId: 'request-1', siteId: 'jobkorea' },
      { url: 'https://untrusted.example/' }, sendResponse);

    expect(returnValue).toBe(false);
    expect(sendResponse).toHaveBeenCalledWith(expect.objectContaining({ status: 'validation-error' }));
    expect(tabsCreate).not.toHaveBeenCalled();
  });

  it('accepts the local IPv4 preview origin through the extension message boundary', async () => {
    const returnValue = listener?.({ type: 'invalid-request' }, { url: 'http://127.0.0.1:4173/' }, sendResponse);
    await vi.waitFor(() => expect(sendResponse).toHaveBeenCalledTimes(1));

    expect(returnValue).toBe(true);
    expect(sendResponse).toHaveBeenCalledWith(expect.objectContaining({
      status: 'validation-error',
      message: '동기화 요청 형식이 올바르지 않습니다.',
    }));
    expect(tabsCreate).not.toHaveBeenCalled();
  });

  it('declares only the localhost and IPv4 loopback app origins in the extension manifest', () => {
    const manifest = JSON.parse(readFileSync(resolve(process.cwd(), 'extension/manifest.json'), 'utf8')) as {
      externally_connectable: { matches: string[] };
    };

    expect(manifest.externally_connectable.matches).toEqual([
      'http://localhost:4173/*',
      'http://127.0.0.1:4173/*',
    ]);
  });

  it('blocks Wanted before opening or reading a site tab', async () => {
    const returnValue = listener?.({ type: 'autoresume.sync', requestId: 'request-2', siteId: 'wanted', mode: 'inspect' },
      { url: 'http://localhost:4173/' }, sendResponse);
    await vi.waitFor(() => expect(sendResponse).toHaveBeenCalledTimes(1));

    expect(returnValue).toBe(true);
    expect(sendResponse).toHaveBeenCalledWith(expect.objectContaining({ status: 'policy-blocked' }));
    expect(tabsCreate).not.toHaveBeenCalled();
  });

  it('requires an inspection session and rejects apply after the tab moves to another resume', async () => {
    const inspection = {
      type: 'autoresume.sync',
      requestId: 'request-inspect',
      mode: 'inspect',
      siteId: 'jobkorea',
      editUrl: 'https://www.jobkorea.co.kr/User/Resume/Edit?RNo=resume-A',
      sections: [{
        sectionId: 'career',
        variantId: 'career-v1',
        sectionLabel: '경력',
        entries: [{
          id: 'career-entry',
          title: 'Synthetic Company',
          fields: [{ id: 'period-field', key: 'period', label: '기간', targetLabel: '근무 기간', value: '2020.01 - 2021.01' }],
        }],
      }],
    };
    const inspectionResponse = vi.fn<ResponseCallback>();
    listener?.(inspection, { url: 'http://localhost:4173/' }, inspectionResponse);
    await vi.waitFor(() => expect(inspectionResponse).toHaveBeenCalledOnce());
    const inspected = inspectionResponse.mock.calls[0][0] as { status: string; tabId?: number; inspectionId?: string };
    expect(inspected.status).toBe('ready');
    expect(inspected.inspectionId).toBeTruthy();

    activeTab = { ...activeTab, url: 'https://www.jobkorea.co.kr/User/Resume/Edit?RNo=resume-B' };
    tabsSendMessage.mockClear();
    const applyResponse = vi.fn<ResponseCallback>();
    listener?.({ ...inspection, requestId: 'request-apply', mode: 'apply', tabId: inspected.tabId, inspectionId: inspected.inspectionId },
      { url: 'http://localhost:4173/' }, applyResponse);
    await vi.waitFor(() => expect(applyResponse).toHaveBeenCalledOnce());

    expect(applyResponse).toHaveBeenCalledWith(expect.objectContaining({ status: 'manual-step' }));
    expect(tabsSendMessage).not.toHaveBeenCalled();
  });
});
