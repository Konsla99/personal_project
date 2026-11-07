export const SECTION_DEFINITIONS = [
  { id: 'profile', label: '개인 프로필' },
  { id: 'selfIntroduction', label: '자기소개' },
  { id: 'career', label: '경력' },
  { id: 'education', label: '학력' },
  { id: 'skills', label: '기술' },
  { id: 'experience', label: '경험' },
  { id: 'projects', label: '프로젝트' },
  { id: 'unclassified', label: '미분류 원문' },
] as const;

export type ResumeSectionId = (typeof SECTION_DEFINITIONS)[number]['id'];

export type CanonicalFieldId =
  | 'name'
  | 'email'
  | 'phone'
  | 'location'
  | 'github'
  | 'blog'
  | 'headline'
  | 'introduction'
  | 'careerSummary'
  | 'organization'
  | 'department'
  | 'role'
  | 'period'
  | 'institution'
  | 'degree'
  | 'major'
  | 'skills'
  | 'responsibilities'
  | 'achievements'
  | 'category'
  | 'objective'
  | 'details'
  | 'technologies'
  | 'projectTitle';

export type SiteId = 'jobkorea' | 'saramin' | 'catch' | 'remember' | 'wanted';
export type SitePolicyStatus = 'user-directed' | 'permission-required';

export interface SourceRef {
  sourceLabel: string;
  fileName: string;
  headingPath: string[];
  modifiedAt: number;
}

export interface ResumeField {
  id: string;
  key: CanonicalFieldId | `custom:${string}`;
  label: string;
  value: string;
  sourceRefs: SourceRef[];
}

export interface ResumeEntry {
  id: string;
  title: string;
  fields: ResumeField[];
  rawMarkdown: string;
  sourceRefs: SourceRef[];
}

export interface SectionVariant {
  id: string;
  sectionId: ResumeSectionId;
  label: string;
  entries: ResumeEntry[];
  sourceRefs: SourceRef[];
  origin: 'imported' | 'merged' | 'user';
}

export interface ProfilePreset {
  id: string;
  name: string;
  sectionVariantIds: Partial<Record<ResumeSectionId, string>>;
}

export interface SiteConfig {
  siteId: SiteId;
  editUrl: string;
  presetId: string;
  enabledSections: ResumeSectionId[];
  fieldMappings: Record<string, string>;
  fieldOccurrences?: Record<string, number>;
}

export interface SyncHistoryEntry {
  id: string;
  siteId: SiteId;
  status: 'ready' | 'unsupported' | 'validation-error' | 'saved' | 'manual-step' | 'policy-blocked' | 'failed';
  message: string;
  createdAt: number;
}

export interface ImportedSource {
  sourceRef: SourceRef;
  rawMarkdown: string;
}

export interface FieldConflict {
  sectionId: ResumeSectionId;
  entryTitle: string;
  fieldKey: string;
  values: Array<{ value: string; sourceRefs: SourceRef[]; variantId: string }>;
}

export interface ImportPreview {
  variants: SectionVariant[];
  duplicateCandidates: Array<{ firstVariantId: string; secondVariantId: string }>;
  conflicts: FieldConflict[];
  sourceOrder: SourceRef[];
  documents: ImportedSource[];
}

export interface ResumeWorkspace {
  schemaVersion: 1;
  updatedAt: number;
  variants: SectionVariant[];
  presets: ProfilePreset[];
  activePresetId: string;
  sites: Record<SiteId, SiteConfig>;
  extensionId: string;
  syncHistory: SyncHistoryEntry[];
  sourceDocuments: ImportedSource[];
  importReview: {
    duplicateCandidates: ImportPreview['duplicateCandidates'];
    conflicts: FieldConflict[];
    sourceOrder: SourceRef[];
  };
}
