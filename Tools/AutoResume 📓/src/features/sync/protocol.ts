import type { ResumeSectionId, ResumeWorkspace, SiteId, SyncHistoryEntry } from '../profile/model';
import { SECTION_DEFINITIONS } from '../profile/model';
import { siteFieldLabel } from '../sites/catalog';

export type SyncMode = 'inspect' | 'apply';
export type SyncStatus = SyncHistoryEntry['status'];
export type FieldStatus = 'ready' | 'unsupported' | 'validation-error' | 'skipped';

export interface SectionFieldPayload {
  id: string;
  key: string;
  label: string;
  targetLabel: string;
  targetOccurrence?: number;
  targetCount?: number;
  value: string;
}

export interface SectionEntryPayload {
  id: string;
  title: string;
  fields: SectionFieldPayload[];
}

export interface SectionPayload {
  sectionId: ResumeSectionId;
  variantId: string;
  sectionLabel: string;
  entries: SectionEntryPayload[];
}

export interface SyncRequest {
  type: 'autoresume.sync';
  requestId: string;
  mode: SyncMode;
  siteId: SiteId;
  editUrl: string;
  tabId?: number;
  inspectionId?: string;
  sections: SectionPayload[];
}

export interface FieldResult {
  sectionId: ResumeSectionId;
  entryId: string;
  fieldKey: string;
  targetLabel: string;
  targetOccurrence?: number;
  targetCount?: number;
  proposedValue: string;
  status: FieldStatus;
  message?: string;
}

export interface SyncResult {
  type: 'autoresume.result';
  requestId: string;
  siteId: SiteId;
  status: SyncStatus;
  fieldResults: FieldResult[];
  message: string;
  tabId?: number;
  inspectionId?: string;
  completedAt: number;
}

export function createSyncRequest(workspace: ResumeWorkspace, siteId: SiteId, mode: SyncMode, tabId?: number): SyncRequest {
  const config = workspace.sites[siteId];
  const preset = workspace.presets.find((item) => item.id === config.presetId);
  if (!preset) throw new Error('이 사이트에 적용할 프로필 선택안을 찾지 못했습니다.');
  const sections = config.enabledSections.flatMap((sectionId) => {
    const variantId = preset.sectionVariantIds[sectionId];
    const variant = workspace.variants.find((item) => item.id === variantId);
    if (!variantId || !variant) return [];
    const definition = SECTION_DEFINITIONS.find((item) => item.id === sectionId)!;
    return [{
      sectionId,
      variantId,
      sectionLabel: definition.label,
      entries: variant.entries.map((entry) => ({
        id: entry.id,
        title: entry.title,
        fields: entry.fields.map((field) => ({
          id: field.id,
          key: field.key,
          label: field.label,
          targetLabel: siteFieldLabel(config, sectionId, field.key),
          value: field.value,
        })).filter((field) => Boolean(field.value.trim())),
      })).filter((entry) => entry.fields.length > 0),
    }];
  });
  const fieldsByLabel = new Map<string, Array<{ field: SectionFieldPayload; mappingKey: string }>>();
  for (const section of sections) {
    for (const entry of section.entries) {
      for (const field of entry.fields) {
        const normalizedLabel = field.targetLabel.normalize('NFC').toLocaleLowerCase('ko-KR').replace(/[^\p{L}\p{N}]/gu, '');
        if (!normalizedLabel) continue;
        fieldsByLabel.set(normalizedLabel, [...(fieldsByLabel.get(normalizedLabel) ?? []), { field, mappingKey: `${entry.id}:${field.id}` }]);
      }
    }
  }
  for (const fields of fieldsByLabel.values()) {
    const usedOccurrences = new Set<number>();
    fields.forEach(({ field, mappingKey }, index) => {
      const configuredOccurrence = config.fieldOccurrences?.[mappingKey];
      const isConfiguredOccurrenceAvailable = configuredOccurrence !== undefined && Number.isInteger(configuredOccurrence) &&
        configuredOccurrence >= 1 && configuredOccurrence <= fields.length && !usedOccurrences.has(configuredOccurrence);
      const preferredOccurrence = isConfiguredOccurrenceAvailable ? configuredOccurrence : index + 1;
      const occurrence = usedOccurrences.has(preferredOccurrence)
        ? Array.from({ length: fields.length }, (_, position) => position + 1).find((candidate) => !usedOccurrences.has(candidate)) ?? index + 1
        : preferredOccurrence;
      field.targetOccurrence = occurrence;
      field.targetCount = fields.length;
      usedOccurrences.add(occurrence);
    });
  }
  return {
    type: 'autoresume.sync',
    requestId: globalThis.crypto?.randomUUID?.() ?? `req-${Date.now()}-${Math.random().toString(36).slice(2)}`,
    mode,
    siteId,
    editUrl: config.editUrl,
    ...(tabId === undefined ? {} : { tabId }),
    sections,
  };
}

export function syncPayloadMatches(left: SyncRequest, right: SyncRequest): boolean {
  return left.siteId === right.siteId && left.editUrl === right.editUrl &&
    JSON.stringify(left.sections) === JSON.stringify(right.sections);
}

export function fieldsFromRequest(request: SyncRequest): FieldResult[] {
  return request.sections.flatMap((section) => section.entries.flatMap((entry) => entry.fields.map((field) => ({
    sectionId: section.sectionId,
    entryId: entry.id,
    fieldKey: field.key,
    targetLabel: field.targetLabel,
    targetOccurrence: field.targetOccurrence,
    targetCount: field.targetCount,
    proposedValue: field.value,
    status: 'ready' as const,
  }))));
}

export function isSyncResult(value: unknown): value is SyncResult {
  if (typeof value !== 'object' || value === null) return false;
  const record = value as Record<string, unknown>;
  return record.type === 'autoresume.result' && typeof record.requestId === 'string' &&
    typeof record.siteId === 'string' && typeof record.status === 'string' &&
    Array.isArray(record.fieldResults) && typeof record.message === 'string';
}
