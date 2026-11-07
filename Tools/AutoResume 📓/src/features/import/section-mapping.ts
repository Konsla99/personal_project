import type { CanonicalFieldId, ResumeSectionId } from '../profile/model';

const sectionRules: Array<[RegExp, ResumeSectionId]> = [
  [/ai\s*(?:활용|experience).*워크플로우|ai experience|워크플로우/, 'experience'],
  [/개인\s*정보|about\s*me|profile|프로필/, 'profile'],
  [/자기\s*소개|self[\s-]*introduction/, 'selfIntroduction'],
  [/학력|education|academic/, 'education'],
  [/기술|skill|technical/, 'skills'],
  [/경력|work\s*experience|career|experiences/, 'career'],
  [/프로젝트|project|사이드\s*프로젝트/, 'projects'],
  [/경험|experience/, 'experience'],
];

export function normalizeLabel(label: string): string {
  return label
    .normalize('NFC')
    .replace(/<!--.*?-->/g, '')
    .replace(/[*_`~]/g, '')
    .replace(/\[[^\]]*\]\([^)]*\)/g, (match) => match.slice(1, match.indexOf(']')))
    .replace(/[\s()[\]{}·/_-]+/g, '')
    .toLocaleLowerCase('ko-KR');
}

export function sectionForHeading(heading: string): ResumeSectionId | null {
  const normalized = heading.normalize('NFC').trim().toLocaleLowerCase('ko-KR');
  return sectionRules.find(([pattern]) => pattern.test(normalized))?.[1] ?? null;
}

const aliases: Array<[CanonicalFieldId, string[]]> = [
  ['name', ['이름', '성명', 'name']],
  ['email', ['이메일', 'email', 'e-mail']],
  ['phone', ['전화번호', '연락처', '휴대폰', '핸드폰', 'phone']],
  ['location', ['거주지', '주소', '거주지역', 'location']],
  ['github', ['깃허브', 'github']],
  ['blog', ['블로그', 'blog']],
  ['headline', ['직무', '한줄 소개', '히어로 타이틀', '직무 소개', 'headline']],
  ['introduction', ['소개글', '자기소개', '한줄 요약', '히어로 요약 소개', 'introduction']],
  ['careerSummary', ['요약 경력', '경력 요약', 'career summary']],
  ['organization', ['소속', '회사', '회사명', '기업명', 'organization']],
  ['department', ['부서', '소속 부서', 'department']],
  ['role', ['직급', '역할', '직급/역할', '직무/직급', 'role']],
  ['period', ['기간', '재직 기간', '수행 기간', 'period']],
  ['institution', ['학교명', '학교', '대학', 'institution']],
  ['degree', ['학위', 'degree']],
  ['major', ['전공', 'major']],
  ['skills', ['기술 스택', '보유 기술', '기술', 'skills', 'language', 'system & frameworks', 'collaboration & tools']],
  ['responsibilities', ['수행 업무', '담당 업무', '담당업무', '주요 업무', 'responsibilities']],
  ['achievements', ['주요 성과', '성과', 'achievements']],
  ['category', ['카테고리', '분야', 'category']],
  ['objective', ['프로젝트 목적', '목표', 'objective']],
  ['details', ['상세 기능 소개', '상세 내용', '세부 내용', 'details']],
  ['technologies', ['사용 기술', '사용 기술 스택', 'technologies']],
  ['projectTitle', ['프로젝트명', '프로젝트 제목', 'project title']],
];

const normalizedAliases = new Map<string, CanonicalFieldId>();
for (const [key, labels] of aliases) {
  for (const label of labels) normalizedAliases.set(normalizeLabel(label), key);
}

export function fieldKeyForLabel(label: string): CanonicalFieldId | `custom:${string}` {
  const normalized = normalizeLabel(label);
  return normalizedAliases.get(normalized) ?? `custom:${normalized || 'unlabeled'}`;
}

export function sectionLabel(sectionId: ResumeSectionId): string {
  const labels: Record<ResumeSectionId, string> = {
    profile: '개인 프로필',
    selfIntroduction: '자기소개',
    career: '경력',
    education: '학력',
    skills: '기술',
    experience: '경험',
    projects: '프로젝트',
    unclassified: '미분류 원문',
  };
  return labels[sectionId];
}
