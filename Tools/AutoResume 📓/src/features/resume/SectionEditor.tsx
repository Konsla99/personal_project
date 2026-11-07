import { useEffect, useState, type ChangeEvent } from 'react';
import { SECTION_DEFINITIONS, type ResumeEntry, type ResumeField, type ResumeSectionId, type SectionVariant } from '../profile/model';

interface SectionEditorProps {
  sectionId: ResumeSectionId;
  variants: SectionVariant[];
  selectedVariantId?: string;
  sharedPresetCount: number;
  onSelectVariant: (variantId: string) => void;
  onChangeVariant: (variant: SectionVariant) => void;
  onCreateVariant: (sectionId: ResumeSectionId) => void;
  onRenameVariant: (variantId: string, label: string) => void;
  onDeleteVariant: (variantId: string) => void;
}

function createId(prefix: string) {
  return `${prefix}-${globalThis.crypto?.randomUUID?.() ?? Math.random().toString(36).slice(2)}`;
}

export default function SectionEditor({
  sectionId,
  variants,
  selectedVariantId,
  sharedPresetCount,
  onSelectVariant,
  onChangeVariant,
  onCreateVariant,
  onRenameVariant,
  onDeleteVariant,
}: SectionEditorProps) {
  const definition = SECTION_DEFINITIONS.find((section) => section.id === sectionId)!;
  const variant = variants.find((item) => item.id === selectedVariantId);
  const [labelDraft, setLabelDraft] = useState(variant?.label ?? '');

  useEffect(() => {
    setLabelDraft(variant?.label ?? '');
  }, [variant?.id, variant?.label]);

  const replaceEntry = (entryId: string, update: (entry: ResumeEntry) => ResumeEntry) => {
    if (!variant) return;
    onChangeVariant({
      ...variant,
      entries: variant.entries.map((entry) => entry.id === entryId ? update(entry) : entry),
    });
  };

  const updateField = (entryId: string, fieldId: string, changes: Partial<ResumeField>) => {
    replaceEntry(entryId, (entry) => ({
      ...entry,
      fields: entry.fields.map((field) => field.id === fieldId ? { ...field, ...changes } : field),
    }));
  };

  const addEntry = () => {
    if (!variant) return onCreateVariant(sectionId);
    const entry: ResumeEntry = {
      id: createId('entry'),
      title: `${definition.label} 항목 ${variant.entries.length + 1}`,
      fields: [],
      rawMarkdown: '',
      sourceRefs: [],
    };
    onChangeVariant({ ...variant, entries: [...variant.entries, entry] });
  };

  const addField = (entryId: string) => {
    const fieldId = createId('field');
    replaceEntry(entryId, (entry) => ({
      ...entry,
      fields: [...entry.fields, {
        id: fieldId,
        key: `custom:${fieldId}`,
        label: '새 항목',
        value: '',
        sourceRefs: [],
      }],
    }));
  };

  const changeTitle = (event: ChangeEvent<HTMLInputElement>, entryId: string) => {
    replaceEntry(entryId, (entry) => ({ ...entry, title: event.target.value }));
  };

  return (
    <section className="section-card" id={`section-${sectionId}`}>
      <div className="section-heading">
        <div>
          <p className="eyebrow">공통 섹션</p>
          <h2>{definition.label}</h2>
        </div>
        <div className="variant-controls">
          <label>
            <span>적용할 대안</span>
            <select
              aria-label={`${definition.label} 적용할 대안`}
              value={variant?.id ?? ''}
              onChange={(event) => onSelectVariant(event.target.value)}
            >
              <option value="" disabled>대안 선택</option>
              {variants.map((item) => (
                <option key={item.id} value={item.id}>{item.label}</option>
              ))}
            </select>
          </label>
          <button className="button button-secondary" type="button" onClick={() => onCreateVariant(sectionId)}>
            대안 복제
          </button>
        </div>
      </div>

      {!variant ? (
        <div className="empty-section">
          <p>이 섹션에 저장된 내용이 없습니다.</p>
          <button className="button button-primary" type="button" onClick={() => onCreateVariant(sectionId)}>내용 추가</button>
        </div>
      ) : (
        <>
          <div className="variant-meta">
            <span className={`pill ${variant.origin === 'merged' ? 'pill-accent' : ''}`}>
              {variant.origin === 'merged' ? '우선순위 병합안' : variant.origin === 'imported' ? '원본 대안' : '직접 만든 대안'}
            </span>
            <label className="variant-name-label">
              <span>대안 이름</span>
              <input
                aria-label={`${definition.label} 대안 이름`}
                value={labelDraft}
                onChange={(event) => setLabelDraft(event.target.value)}
                onBlur={() => {
                  const normalizedLabel = labelDraft.trim();
                  if (normalizedLabel) onRenameVariant(variant.id, normalizedLabel);
                  else setLabelDraft(variant.label);
                }}
                onKeyDown={(event) => {
                  if (event.key === 'Escape') setLabelDraft(variant.label);
                }}
              />
            </label>
            {variant.sourceRefs.length > 0 && (
              <span>출처 {variant.sourceRefs.map((source) => source.sourceLabel).filter((name, index, all) => all.indexOf(name) === index).join(' · ')}</span>
            )}
            <button
              className="icon-button danger-text variant-delete"
              type="button"
              aria-label={`${definition.label} 대안 삭제`}
              onClick={() => onDeleteVariant(variant.id)}
            >
              대안 삭제
            </button>
          </div>
          {sharedPresetCount > 1 && (
            <p className="shared-variant-warning">이 대안은 {sharedPresetCount}개 선택안에서 함께 사용 중입니다. 한 선택안만 바꾸려면 먼저 대안을 복제하세요.</p>
          )}

          {variant.entries.length === 0 && <p className="muted">아직 항목이 없습니다. 항목을 추가해 내용을 입력하세요.</p>}

          <div className="entry-list">
            {variant.entries.map((entry, entryIndex) => (
              <article className="entry-card" key={entry.id}>
                <div className="entry-heading">
                  <label className="entry-title-label">
                    <span>항목 이름</span>
                    <input value={entry.title} onChange={(event) => changeTitle(event, entry.id)} />
                  </label>
                  <button
                    className="icon-button danger-text"
                    type="button"
                    aria-label={`${entry.title || `항목 ${entryIndex + 1}`} 삭제`}
                    onClick={() => onChangeVariant({ ...variant, entries: variant.entries.filter((item) => item.id !== entry.id) })}
                  >
                    삭제
                  </button>
                </div>

                {entry.fields.map((field) => (
                  <div className="field-row" key={field.id}>
                    <div className="field-label-wrap">
                      <label>
                        <span>필드 이름</span>
                        <input
                          value={field.label}
                          onChange={(event) => updateField(entry.id, field.id, { label: event.target.value })}
                        />
                      </label>
                      <span className="field-key">{field.key}</span>
                    </div>
                    <label className="field-value-wrap">
                      <span>내용</span>
                      <textarea
                        rows={Math.max(2, Math.min(7, field.value.split('\n').length + 1))}
                        value={field.value}
                        onChange={(event) => updateField(entry.id, field.id, { value: event.target.value })}
                      />
                    </label>
                    <button
                      className="icon-button danger-text field-delete"
                      type="button"
                      aria-label={`${field.label} 필드 삭제`}
                      onClick={() => replaceEntry(entry.id, (item) => ({ ...item, fields: item.fields.filter((candidate) => candidate.id !== field.id) }))}
                    >
                      제거
                    </button>
                  </div>
                ))}

                <button className="text-button" type="button" onClick={() => addField(entry.id)}>＋ 필드 추가</button>

                <details className="source-details">
                  <summary>원본 문안과 출처 보기</summary>
                  {entry.sourceRefs.length > 0 && (
                    <ul className="source-list">
                      {entry.sourceRefs.map((ref, index) => (
                        <li key={`${ref.sourceLabel}-${ref.headingPath.join('/')}-${index}`}>
                          <strong>{ref.sourceLabel}</strong> · {ref.fileName} · {ref.headingPath.join(' › ')}
                        </li>
                      ))}
                    </ul>
                  )}
                  <textarea
                    aria-label={`${entry.title} 원본 Markdown`}
                    className="raw-markdown"
                    value={entry.rawMarkdown}
                    onChange={(event) => replaceEntry(entry.id, (item) => ({ ...item, rawMarkdown: event.target.value }))}
                    rows={Math.max(4, Math.min(12, entry.rawMarkdown.split('\n').length))}
                  />
                </details>
              </article>
            ))}
          </div>
          <button className="button button-secondary add-entry" type="button" onClick={addEntry}>＋ 항목 추가</button>
        </>
      )}
    </section>
  );
}
