import type { ResumeWorkspace } from './model';

const DATABASE_NAME = 'autoresume-local';
const DATABASE_VERSION = 1;
const STORE_NAME = 'workspace';
const WORKSPACE_KEY = 'main';

export class WorkspaceConflictError extends Error {
  constructor() {
    super('다른 AutoResume 탭에서 최신 이력서를 저장했습니다. 현재 편집은 덮어쓰지 않았습니다. JSON 백업 후 새로고침해 주세요.');
    this.name = 'WorkspaceConflictError';
  }
}

function openDatabase(): Promise<IDBDatabase> {
  if (!globalThis.indexedDB) return Promise.reject(new Error('이 브라우저에서는 IndexedDB를 사용할 수 없습니다.'));
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DATABASE_NAME, DATABASE_VERSION);
    request.onupgradeneeded = () => {
      if (!request.result.objectStoreNames.contains(STORE_NAME)) request.result.createObjectStore(STORE_NAME);
    };
    request.onsuccess = () => {
      request.result.onversionchange = () => request.result.close();
      resolve(request.result);
    };
    request.onerror = () => reject(request.error ?? new Error('로컬 이력서 저장소를 열지 못했습니다.'));
    request.onblocked = () => reject(new Error('다른 탭이 데이터베이스 업그레이드를 막고 있습니다. AutoResume 탭을 새로고침해 주세요.'));
  });
}

export async function loadWorkspace(): Promise<ResumeWorkspace | null> {
  const database = await openDatabase();
  try {
    return await new Promise((resolve, reject) => {
      const transaction = database.transaction(STORE_NAME, 'readonly');
      const request = transaction.objectStore(STORE_NAME).get(WORKSPACE_KEY);
      request.onsuccess = () => resolve((request.result as ResumeWorkspace | undefined) ?? null);
      request.onerror = () => reject(request.error ?? new Error('저장된 이력서를 읽지 못했습니다.'));
      transaction.onabort = () => reject(transaction.error ?? new Error('저장 읽기가 중단되었습니다.'));
    });
  } finally {
    database.close();
  }
}

export async function saveWorkspace(workspace: ResumeWorkspace, expectedUpdatedAt: number): Promise<void> {
  const database = await openDatabase();
  try {
    await new Promise<void>((resolve, reject) => {
      const transaction = database.transaction(STORE_NAME, 'readwrite');
      const store = transaction.objectStore(STORE_NAME);
      const request = store.get(WORKSPACE_KEY);
      let conflict = false;
      request.onsuccess = () => {
        const stored = request.result as ResumeWorkspace | undefined;
        const currentUpdatedAt = typeof stored?.updatedAt === 'number' ? stored.updatedAt : 0;
        if (currentUpdatedAt !== expectedUpdatedAt) {
          conflict = true;
          transaction.abort();
          return;
        }
        store.put(workspace, WORKSPACE_KEY);
      };
      request.onerror = () => reject(request.error ?? new Error('저장된 이력서를 확인하지 못했습니다.'));
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(conflict
        ? new WorkspaceConflictError()
        : transaction.error ?? new Error('이력서를 저장하지 못했습니다.'));
      transaction.onabort = () => reject(conflict
        ? new WorkspaceConflictError()
        : transaction.error ?? new Error('저장 작업이 중단되었습니다.'));
    });
  } finally {
    database.close();
  }
}

export async function clearWorkspace(): Promise<void> {
  const database = await openDatabase();
  try {
    await new Promise<void>((resolve, reject) => {
      const transaction = database.transaction(STORE_NAME, 'readwrite');
      transaction.objectStore(STORE_NAME).delete(WORKSPACE_KEY);
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(transaction.error ?? new Error('로컬 이력서 데이터를 삭제하지 못했습니다.'));
    });
  } finally {
    database.close();
  }
}
