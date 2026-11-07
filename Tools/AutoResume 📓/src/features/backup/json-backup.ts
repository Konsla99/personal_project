import { SECTION_DEFINITIONS, type ResumeWorkspace, type SiteId, type SyncHistoryEntry } from '../profile/model';

const SITE_IDS: SiteId[] = ['jobkorea', 'saramin', 'catch', 'remember', 'wanted'];
const HISTORY_STATUSES: SyncHistoryEntry['status'][] = ['ready', 'unsupported', 'validation-error', 'saved', 'manual-step', 'policy-blocked', 'failed'];
const SECTION_IDS = SECTION_DEFINITIONS.map((section) => section.id);

export function exportWorkspace(workspace: ResumeWorkspace): Blob {
  return new Blob([JSON.stringify(workspace, null, 2)], { type: 'application/json;charset=utf-8' });
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isSourceRef(value: unknown): boolean {
  return isRecord(value) && typeof value.sourceLabel === 'string' && typeof value.fileName === 'string' &&
    isStringArray(value.headingPath) && typeof value.modifiedAt === 'number';
}

function isSourceRefArray(value: unknown): boolean {
  return Array.isArray(value) && value.every(isSourceRef);
}

function isField(value: unknown): boolean {
  return isRecord(value) && typeof value.id === 'string' && typeof value.key === 'string' &&
    typeof value.label === 'string' && typeof value.value === 'string' && isSourceRefArray(value.sourceRefs);
}

function isEntry(value: unknown): boolean {
  return isRecord(value) && typeof value.id === 'string' && typeof value.title === 'string' &&
    Array.isArray(value.fields) && value.fields.every(isField) && typeof value.rawMarkdown === 'string' && isSourceRefArray(value.sourceRefs);
}

function isVariant(value: unknown): boolean {
  const sectionIds = SECTION_DEFINITIONS.map((section) => section.id);
  return isRecord(value) && typeof value.id === 'string' && sectionIds.includes(value.sectionId as never) &&
    typeof value.label === 'string' && Array.isArray(value.entries) && value.entries.every(isEntry) &&
    isSourceRefArray(value.sourceRefs) && ['imported', 'merged', 'user'].includes(String(value.origin));
}

function isPreset(value: unknown): boolean {
  if (!isRecord(value) || typeof value.id !== 'string' || typeof value.name !== 'string' || !isRecord(value.sectionVariantIds)) return false;
  return Object.entries(value.sectionVariantIds).every(([section, variantId]) => SECTION_IDS.includes(section as never) && typeof variantId === 'string');
}

function isSiteConfig(value: unknown, siteId: SiteId): boolean {
  return isRecord(value) && value.siteId === siteId && typeof value.editUrl === 'string' &&
    typeof value.presetId === 'string' && Array.isArray(value.enabledSections) &&
    value.enabledSections.every((section) => SECTION_DEFINITIONS.some((item) => item.id === section)) &&
    isRecord(value.fieldMappings) && Object.values(value.fieldMappings).every((mapping) => typeof mapping === 'string') &&
    (value.fieldOccurrences === undefined || (isRecord(value.fieldOccurrences) &&
      Object.values(value.fieldOccurrences).every((occurrence) => Number.isInteger(occurrence) && Number(occurrence) >= 1)));
}

function isDuplicateCandidate(value: unknown): boolean {
  return isRecord(value) && typeof value.firstVariantId === 'string' && typeof value.secondVariantId === 'string';
}

function isConflict(value: unknown): boolean {
  return isRecord(value) && SECTION_IDS.includes(value.sectionId as never) && typeof value.entryTitle === 'string' &&
    typeof value.fieldKey === 'string' && Array.isArray(value.values) && value.values.every((item) =>
      isRecord(item) && typeof item.value === 'string' && isSourceRefArray(item.sourceRefs) && typeof item.variantId === 'string');
}

export function validateWorkspace(value: unknown): value is ResumeWorkspace {
  if (!isRecord(value) || value.schemaVersion !== 1) return false;
  if (!Array.isArray(value.variants) || !value.variants.every(isVariant) || !Array.isArray(value.presets) ||
    value.presets.length === 0 || !value.presets.every(isPreset) || !Array.isArray(value.syncHistory)) return false;
  const sites = value.sites;
  if (!isRecord(sites) || typeof value.activePresetId !== 'string') return false;
  if (typeof value.updatedAt !== 'number' || typeof value.extensionId !== 'string') return false;
  if (!Array.isArray(value.sourceDocuments) || !value.sourceDocuments.every((source) => isRecord(source) && isSourceRef(source.sourceRef) && typeof source.rawMarkdown === 'string')) return false;
  if (!isRecord(value.importReview) || !Array.isArray(value.importReview.duplicateCandidates) ||
    !Array.isArray(value.importReview.conflicts) || !Array.isArray(value.importReview.sourceOrder) ||
    !value.importReview.sourceOrder.every(isSourceRef) || !value.importReview.duplicateCandidates.every(isDuplicateCandidate) ||
    !value.importReview.conflicts.every(isConflict)) return false;
  if (!value.syncHistory.every((item) => isRecord(item) && typeof item.id === 'string' && SITE_IDS.includes(item.siteId as SiteId) &&
    HISTORY_STATUSES.includes(item.status as SyncHistoryEntry['status']) && typeof item.message === 'string' && typeof item.createdAt === 'number')) return false;
  const variantById = new Map((value.variants as Array<Record<string, unknown>>).map((variant) => [variant.id, variant]));
  const presetIds = new Set((value.presets as Array<Record<string, unknown>>).map((preset) => preset.id));
  const presetsAreLinked = (value.presets as Array<Record<string, unknown>>).every((preset) => {
    const selected = preset.sectionVariantIds as Record<string, string>;
    return Object.entries(selected).every(([sectionId, variantId]) => variantById.get(variantId)?.sectionId === sectionId);
  });
  return SITE_IDS.every((siteId) => isSiteConfig(sites[siteId], siteId) && presetIds.has((sites[siteId] as Record<string, unknown>).presetId)) &&
    value.presets.some((preset) => (preset as Record<string, unknown>).id === value.activePresetId) && presetsAreLinked;
}

export async function importWorkspace(file: File): Promise<ResumeWorkspace> {
  let parsed: unknown;
  try {
    parsed = JSON.parse(await file.text());
  } catch {
    throw new Error('백업 파일을 JSON으로 읽지 못했습니다. 기존 데이터는 유지됩니다.');
  }
  if (!validateWorkspace(parsed)) throw new Error('AutoResume 백업 형식이나 버전이 올바르지 않습니다. 기존 데이터는 유지됩니다.');
  return parsed;
}
