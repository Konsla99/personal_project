import type { SyncRequest, SyncResult } from './protocol';
import { SECTION_DEFINITIONS } from '../profile/model';

interface SyncReviewPanelProps {
  request: SyncRequest;
  result: SyncResult;
  applying: boolean;
  onApply: () => void;
  onClose: () => void;
}

const statusLabels = {
  ready: '입력 가능',
  unsupported: '필드를 찾지 못함',
  'validation-error': '길이·형식 확인 필요',
  skipped: '건너뜀',
};

export default function SyncReviewPanel({ request, result, applying, onApply, onClose }: SyncReviewPanelProps) {
  const readyCount = result.fieldResults.filter((field) => field.status === 'ready').length;
  return (
    <section className="sync-review" aria-live="polite">
      <div className="sync-review-heading">
        <div>
          <p className="eyebrow">{request.siteId.toLocaleUpperCase()} · 동기화 검토</p>
          <h2>{request.mode === 'apply' ? '입력한 내용을 확인하고 사이트에 저장하세요.' : '사이트 필드와 적용 값을 확인하세요.'}</h2>
          <p>{result.message}</p>
        </div>
        <button className="icon-button" type="button" onClick={onClose}>닫기</button>
      </div>
      {result.tabId !== undefined && <p className="hint">사이트 편집 화면을 새 탭으로 열었습니다. 로그인이나 추가 인증이 필요하면 사이트에서 먼저 완료하세요.</p>}
      <div className="sync-result-list">
        {result.fieldResults.map((field, index) => {
          const sectionLabel = SECTION_DEFINITIONS.find((section) => section.id === field.sectionId)?.label ?? field.sectionId;
          const entryTitle = request.sections.flatMap((section) => section.entries).find((entry) => entry.id === field.entryId)?.title ?? '';
          return (
            <article key={`${field.entryId}-${field.fieldKey}-${index}`}>
              <div>
                <small>{sectionLabel} · {entryTitle}</small>
                <strong>{field.targetLabel || '대상 필드명 미설정'}</strong>
                {field.targetCount !== undefined && field.targetCount > 1 && (
                  <small>사이트 화면 입력란 {field.targetOccurrence} / {field.targetCount}</small>
                )}
                <p>{field.proposedValue}</p>
              </div>
              <span className={`field-status field-status-${field.status}`}>
                {request.mode === 'apply' && field.status === 'ready' ? '입력 완료' : statusLabels[field.status]}
              </span>
              {field.message && <small className="field-status-message">{field.message}</small>}
            </article>
          );
        })}
        {result.fieldResults.length === 0 && <p className="muted">검사할 값이 없습니다. 사이트별 섹션 선택을 확인하세요.</p>}
      </div>
      <div className="sync-review-actions">
        <span className="hint">검토 결과 입력 가능 {readyCount}개 · 실제 입력 뒤 사이트에서 저장 버튼을 직접 눌러 완료하세요.</span>
        <button className="button button-primary" type="button" onClick={onApply} disabled={applying || readyCount === 0 || request.tabId === undefined || result.status !== 'ready'}>
          {applying ? '필드에 입력 중…' : '확인한 값 입력하기'}
        </button>
      </div>
    </section>
  );
}
