import type { SyncRequest, SyncResult } from './protocol';
import { isSyncResult } from './protocol';

interface ExtensionRuntime {
  lastError?: { message?: string };
  sendMessage: (extensionId: string, message: SyncRequest, callback: (response: unknown) => void) => void;
}

declare global {
  interface Window {
    chrome?: { runtime?: ExtensionRuntime };
  }
}

export function sendSyncRequest(extensionId: string, request: SyncRequest): Promise<SyncResult> {
  const runtime = window.chrome?.runtime;
  if (!runtime?.sendMessage) return Promise.reject(new Error('Chrome 또는 Edge에서 확장 프로그램 연결을 사용할 수 없습니다.'));
  if (!extensionId.trim()) return Promise.reject(new Error('확장 프로그램 ID를 입력해 주세요.'));

  return new Promise((resolve, reject) => {
    let settled = false;
    const timer = window.setTimeout(() => {
      if (settled) return;
      settled = true;
      reject(new Error('확장 프로그램 응답 시간이 초과되었습니다. 확장 프로그램과 사이트 탭을 확인해 주세요.'));
    }, 45_000);

    try {
      runtime.sendMessage(extensionId, request, (response) => {
        if (settled) return;
        settled = true;
        window.clearTimeout(timer);
        if (runtime.lastError) {
          reject(new Error(runtime.lastError.message ?? '확장 프로그램에 연결하지 못했습니다.'));
          return;
        }
        if (!isSyncResult(response)) {
          reject(new Error('확장 프로그램에서 올바른 결과를 받지 못했습니다. 확장 버전을 확인해 주세요.'));
          return;
        }
        resolve(response);
      });
    } catch (error) {
      window.clearTimeout(timer);
      reject(error instanceof Error ? error : new Error('확장 프로그램 메시지를 보내지 못했습니다.'));
    }
  });
}
