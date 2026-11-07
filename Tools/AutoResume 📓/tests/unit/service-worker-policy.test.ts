import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

type ExternalMessageListener = (message: unknown, sender: { url?: string }, sendResponse: (response: unknown) => void) => boolean;
type ResponseCallback = (response: unknown) => void;

describe('extension service worker request boundary', () => {
  let listener: ExternalMessageListener | undefined;
  let tabsCreate: ReturnType<typeof vi.fn>;
  let sendResponse: ReturnType<typeof vi.fn<ResponseCallback>>;

  beforeEach(async () => {
    vi.resetModules();
    listener = undefined;
    tabsCreate = vi.fn(async () => ({ id: 1, url: 'https://www.jobkorea.co.kr/' }));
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
        get: vi.fn(),
        sendMessage: vi.fn(),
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
});
