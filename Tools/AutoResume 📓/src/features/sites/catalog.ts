import type { ResumeSectionId, SiteConfig, SiteId, SitePolicyStatus } from '../profile/model.ts';

export interface SiteCatalogEntry {
  id: SiteId;
  name: string;
  policy: SitePolicyStatus;
  defaultUrl: string;
  sectionLabels: Record<ResumeSectionId, string>;
  fieldMappings: Record<string, string>;
  policyNote: string;
}

export function sectionFieldMappingKey(sectionId: ResumeSectionId, fieldKey: string): string {
  return `${sectionId}:${fieldKey}`;
}

export function siteFieldLabel(config: SiteConfig, sectionId: ResumeSectionId, fieldKey: string): string {
  return config.fieldMappings[sectionFieldMappingKey(sectionId, fieldKey)] ?? config.fieldMappings[fieldKey] ?? '';
}

const emptySectionLabels: Record<ResumeSectionId, string> = {
  profile: '프로필',
  selfIntroduction: '자기소개',
  career: '경력',
  education: '학력',
  skills: '기술',
  experience: '경험',
  projects: '프로젝트',
  unclassified: '기타',
};

const commonFields = {
  name: '이름', email: '이메일', phone: '전화번호', location: '거주지', github: '깃허브', blog: '블로그',
  headline: '직무', introduction: '자기소개', careerSummary: '경력 요약', organization: '회사명', department: '부서',
  role: '직급/역할', period: '기간', institution: '학교명', degree: '학위', major: '전공', skills: '기술',
  responsibilities: '수행 업무', achievements: '성과', category: '분야', objective: '프로젝트 목적',
  details: '상세 내용', technologies: '사용 기술', projectTitle: '프로젝트명',
};

export const SITE_CATALOG: SiteCatalogEntry[] = [
  {
    id: 'jobkorea',
    name: '잡코리아',
    policy: 'user-directed',
    defaultUrl: 'https://www.jobkorea.co.kr/',
    sectionLabels: { ...emptySectionLabels, profile: '인적 사항', selfIntroduction: '자기소개서', career: '경력', education: '학력', skills: '보유 기술', experience: '경험', projects: '프로젝트' },
    fieldMappings: { ...commonFields, phone: '휴대폰', location: '주소', role: '직급/직책', period: '근무 기간', skills: '보유 기술', responsibilities: '담당 업무', achievements: '주요 성과', details: '상세 내용' },
    policyNote: '사용자가 직접 시작한 본인 이력서 편집 흐름으로 연결합니다.',
  },
  {
    id: 'saramin',
    name: '사람인',
    policy: 'user-directed',
    defaultUrl: 'https://www.saramin.co.kr/',
    sectionLabels: { ...emptySectionLabels, profile: '인적 사항', selfIntroduction: '자기소개서', career: '경력 사항', education: '학력 사항', skills: '보유 역량', experience: '경험', projects: '프로젝트' },
    fieldMappings: { ...commonFields, phone: '휴대폰 번호', location: '주소', headline: '희망 직무', role: '직급/직책', period: '재직 기간', skills: '보유 기술', responsibilities: '담당 업무', achievements: '주요 성과', details: '상세 내용' },
    policyNote: '사용자가 직접 시작한 본인 이력서 편집 흐름으로 연결합니다.',
  },
  {
    id: 'catch',
    name: '캐치',
    policy: 'user-directed',
    defaultUrl: 'https://www.catch.co.kr/',
    sectionLabels: { ...emptySectionLabels, profile: '기본 정보', selfIntroduction: '자기소개', career: '경력', education: '학력', skills: '직무 역량', experience: '경험', projects: '프로젝트' },
    fieldMappings: { ...commonFields, phone: '연락처', location: '거주지', organization: '회사', role: '직급/역할', period: '기간', skills: '기술 스택', responsibilities: '주요 업무', achievements: '성과', objective: '프로젝트 목표', details: '상세 설명' },
    policyNote: '사용자가 직접 시작한 본인 이력서 편집 흐름으로 연결합니다.',
  },
  {
    id: 'remember',
    name: '리멤버',
    policy: 'user-directed',
    defaultUrl: 'https://profile.rememberapp.co.kr/',
    sectionLabels: { ...emptySectionLabels, profile: '프로필', selfIntroduction: '소개', career: '경력', education: '학력', skills: '핵심 역량', experience: '경험', projects: '프로젝트' },
    fieldMappings: { ...commonFields, phone: '전화번호', location: '지역', role: '직급', period: '재직 기간', responsibilities: '담당 업무', achievements: '성과', category: '분야' },
    policyNote: '사용자가 직접 시작한 본인 프로필 편집 흐름으로 연결합니다.',
  },
  {
    id: 'wanted',
    name: '원티드',
    policy: 'permission-required',
    defaultUrl: 'https://www.wanted.co.kr/',
    sectionLabels: { ...emptySectionLabels, profile: '프로필', selfIntroduction: '자기소개', career: '경력', education: '학력', skills: '스킬', experience: '경험', projects: '프로젝트' },
    fieldMappings: { ...commonFields, phone: '전화번호', location: '거주지', github: 'GitHub', organization: '회사', role: '직책', period: '근무 기간', skills: '기술', responsibilities: '주요 업무', achievements: '성과', technologies: '기술 스택' },
    policyNote: '사전 서면 허가가 확인되기 전까지 매핑 미리보기와 복사만 제공합니다.',
  },
];

export function getSite(siteId: SiteId): SiteCatalogEntry {
  const site = SITE_CATALOG.find((item) => item.id === siteId);
  if (!site) throw new Error(`알 수 없는 사이트입니다: ${siteId}`);
  return site;
}

export function isSiteUrlForSite(siteId: SiteId, rawUrl: string): boolean {
  try {
    const candidate = new URL(rawUrl);
    const expected = new URL(getSite(siteId).defaultUrl);
    return candidate.protocol === 'https:' && candidate.hostname === expected.hostname;
  } catch {
    return false;
  }
}

export function normalizeSiteUrlOverrides(value: unknown): Partial<Record<SiteId, string>> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) return {};
  const record = value as Record<string, unknown>;
  return Object.fromEntries(SITE_CATALOG.flatMap((site) => {
    const url = record[site.id];
    return typeof url === 'string' && isSiteUrlForSite(site.id, url) ? [[site.id, url]] : [];
  })) as Partial<Record<SiteId, string>>;
}

export function applyDefaultSiteUrlOverrides(
  sites: Record<SiteId, SiteConfig>,
  overrides: Partial<Record<SiteId, string>>,
): Record<SiteId, SiteConfig> {
  return Object.fromEntries(SITE_CATALOG.map((site) => {
    const current = sites[site.id];
    const override = overrides[site.id];
    return [site.id, current.editUrl === site.defaultUrl && override && isSiteUrlForSite(site.id, override)
      ? { ...current, editUrl: override }
      : current];
  })) as Record<SiteId, SiteConfig>;
}

export function createDefaultSiteConfigs(
  presetId: string,
  sectionIds: ResumeSectionId[],
  siteUrlOverrides: Partial<Record<SiteId, string>> = {},
): Record<SiteId, SiteConfig> {
  return Object.fromEntries(SITE_CATALOG.map((site) => {
    const override = siteUrlOverrides[site.id];
    return [site.id, {
      siteId: site.id,
      editUrl: override && isSiteUrlForSite(site.id, override) ? override : site.defaultUrl,
      presetId,
      enabledSections: [...sectionIds],
      fieldMappings: { ...site.fieldMappings, [sectionFieldMappingKey('education', 'period')]: '' },
      fieldOccurrences: {},
    }];
  })) as Record<SiteId, SiteConfig>;
}
