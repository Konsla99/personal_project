import type {
  FieldConflict,
  ImportPreview,
  ProfilePreset,
  ResumeEntry,
  ResumeField,
  ResumeSectionId,
  ResumeWorkspace,
  SectionVariant,
  SiteId,
  SourceRef,
} from '../profile/model';
import { fieldKeyForLabel, sectionForHeading, sectionLabel } from './section-mapping';
import { createDefaultSiteConfigs } from '../sites/catalog';

interface ImportableFile extends File {
  sourceLabel?: string;
}

interface MutableEntry {
  title: string;
  rawLines: string[];
  fields: ResumeField[];
  sourceRefs: SourceRef[];
  headingPath: string[];
  pendingField: ResumeField | null;
}

function createId(prefix: string): string {
  const uuid = globalThis.crypto?.randomUUID?.();
  return `${prefix}-${uuid ?? Math.random().toString(36).slice(2)}`;
}

function sourceRef(file: File, sourceLabel: string, headingPath: string[]): SourceRef {
  return {
    sourceLabel,
    fileName: file.name,
    headingPath: [...headingPath],
    modifiedAt: file.lastModified || 0,
  };
}

function plainText(value: string): string {
  return value
    .replace(/<!--.*?-->/g, '')
    .replace(/!\[([^\]]*)\]\([^)]*\)/g, '$1')
    .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1')
    .replace(/<[^>]+>/g, '')
    .replace(/\*\*([^*]+)\*\*/g, '$1')
    .replace(/__([^_]+)__/g, '$1')
    .replace(/\*([^*]+)\*/g, '$1')
    .replace(/_([^_]+)_/g, '$1')
    .replace(/`([^`]+)`/g, '$1')
    .trim();
}

function isTemplate(value: string): boolean {
  const normalized = value.normalize('NFC').trim().toLocaleLowerCase('ko-KR');
  return !normalized ||
    /정보를\s*입력|내용을\s*입력|입력해\s*주세요|작성해\s*주세요|입력\s*양식|예시\s*문구|(?:작성|입력)?\s*형식\s*[:：]|sample\s*text|placeholder|\{\{[^}]+\}\}|<[^>]*placeholder/i.test(normalized) ||
    /^(?:상태|status|졸업\s*여부)$/.test(normalized) ||
    /^\s*(?:todo|tbd|n\/a)\s*$/i.test(normalized);
}

function normalizeValue(value: string): string {
  return value.normalize('NFC').trim().replace(/[ \t]+/g, ' ').replace(/\s*\n\s*/g, '\n');
}

function newField(label: string, value: string, ref: SourceRef): ResumeField {
  return {
    id: createId('field'),
    key: fieldKeyForLabel(label),
    label: plainText(label).replace(/:$/, '').trim() || '기타 내용',
    value,
    sourceRefs: [{ ...ref, headingPath: [...ref.headingPath] }],
  };
}

function cleanLabel(label: string): string {
  return plainText(label)
    .replace(/^\s*[-*+]\s*/, '')
    .replace(/^\s*\d+[.)]\s*/, '')
    .replace(/:$/, '')
    .trim();
}

function parseKeyValue(line: string): { label: string; value: string } | null {
  const match = line.match(/^\s*(?:[-*+]\s*)?(?:\d+[.)]\s*)?(?:>\s*)?(?:\*\*)?([^:：|]{1,90}?)(?:\*\*)?\s*[:：]\s*(.*)$/);
  if (!match) return null;
  const label = cleanLabel(match[1]);
  if (!label || label.startsWith('<!--') || /layout|형식|예시\s*문구/i.test(label)) return null;
  return { label, value: match[2].trim() };
}

function uniqueRefs(refs: SourceRef[]): SourceRef[] {
  const seen = new Set<string>();
  return refs.filter((ref) => {
    const key = `${ref.sourceLabel}\u0000${ref.fileName}\u0000${ref.headingPath.join('/')}`;
    if (seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}

function fieldWithSource(label: string, value: string, ref: SourceRef): ResumeField | null {
  const normalizedLabel = label.toLocaleLowerCase('ko-KR');
  const isLinkField = ['github', '깃허브', '블로그', 'blog', '포트폴리오', '웹사이트', '홈페이지', '링크드인', 'website', 'portfolio', 'linkedin']
    .some((candidate) => normalizedLabel.includes(candidate));
  const markdownLinks = isLinkField
    ? [...value.matchAll(/\[[^\]]*\]\((https?:\/\/[^)\s]+)(?:\s+[^)]*)?\)/gi)].map((match) => match[1])
    : [];
  const cleaned = markdownLinks.length > 0 ? markdownLinks.join('\n') : plainText(value);
  if (isTemplate(cleaned)) return null;
  return newField(label, cleaned, ref);
}

async function parseFile(file: File, sourceLabel: string): Promise<SectionVariant[]> {
  const rawMarkdown = await file.text();
  const lines = rawMarkdown.replace(/^\uFEFF/, '').split(/\r?\n/);
  const sections = new Map<ResumeSectionId, ResumeEntry[]>();
  const headingStack: string[] = [];
  let currentSection: ResumeSectionId = 'unclassified';
  let currentSectionTitle = '가져온 원문';
  let currentEntryTitle = '가져온 원문';
  let hasSeenDocumentTitle = false;
  let currentEntry: MutableEntry | null = null;
  let currentEducationEntry: ResumeEntry | null = null;

  const flushPending = (entry: MutableEntry) => {
    if (!entry.pendingField) return;
    if (!isTemplate(entry.pendingField.value)) entry.fields.push(entry.pendingField);
    entry.pendingField = null;
  };

  const flushEntry = () => {
    if (!currentEntry) return;
    flushPending(currentEntry);
    const raw = currentEntry.rawLines.join('\n').trim();
    const hasMeaningfulData = currentEntry.fields.some((field) => !isTemplate(field.value)) || raw.trim().length > 0;
    if (hasMeaningfulData) {
      const fields = [...currentEntry.fields];
      const isSectionHeading = normEntryTitle(currentEntry.title) === normEntryTitle(currentSectionTitle);
      const headingIsEntryTitle = currentEntry.headingPath.at(-1) === currentEntry.title && !isSectionHeading;
      if (headingIsEntryTitle && currentSection === 'career' && !fields.some((field) => field.key === 'organization')) {
        fields.unshift(newField('회사명', currentEntry.title, sourceRef(file, sourceLabel, currentEntry.headingPath)));
      }
      if (headingIsEntryTitle && currentSection === 'projects' && !fields.some((field) => field.key === 'projectTitle')) {
        fields.unshift(newField('프로젝트명', currentEntry.title.replace(/^\s*\d{1,3}\s*[.)-]\s*/, ''), sourceRef(file, sourceLabel, currentEntry.headingPath)));
      }
      const baseEntry: ResumeEntry = {
        id: createId('entry'),
        title: currentEntry.title || currentSectionTitle,
        fields,
        rawMarkdown: raw,
        sourceRefs: uniqueRefs(currentEntry.sourceRefs),
      };
      const groupedFields = new Map<ResumeSectionId, ResumeField[]>();
      for (const field of baseEntry.fields) {
        const targetSection = currentSection === 'profile' && (field.key === 'introduction' || field.key === 'careerSummary')
          ? 'selfIntroduction'
          : currentSection;
        groupedFields.set(targetSection, [...(groupedFields.get(targetSection) ?? []), field]);
      }
      for (const [targetSection, fields] of groupedFields) {
        const entry = { ...baseEntry, id: createId('entry'), fields };
        sections.set(targetSection, [...(sections.get(targetSection) ?? []), entry]);
      }
    }
    currentEntry = null;
  };

  const createEducationEntry = (content: string, rawLine: string): ResumeEntry | null => {
    const parts = content.split('|').map((part) => part.trim());
    const schoolAndMajor = parts[0] ?? '';
    const slashIndex = schoolAndMajor.indexOf('/');
    const datedSchool = schoolAndMajor.match(/\(([^)]*(?:19|20)\d{2}[./-]\d{2}[^)]*)\)\s*$/);
    const structured = slashIndex >= 0 || parts.length > 1 || datedSchool !== null;
    if (!structured) return null;
    const institution = (slashIndex < 0 ? schoolAndMajor : schoolAndMajor.slice(0, slashIndex))
      .replace(datedSchool?.[0] ?? '', '').trim();
    const majorAndStatus = slashIndex < 0 ? '' : schoolAndMajor.slice(slashIndex + 1).trim();
    const statusMatch = majorAndStatus.match(/\(([^)]+)\)\s*$/);
    const major = majorAndStatus.replace(/\s*\([^)]*\)\s*$/, '').trim();
    if (!institution) return null;
    const ref = sourceRef(file, sourceLabel, headingStack);
    const fields: ResumeField[] = [];
    const addField = (label: string, value: string) => {
      const field = fieldWithSource(label, value, ref);
      if (field) fields.push(field);
    };
    addField('학교명', institution);
    if (major) addField('전공', major);
    if (statusMatch?.[1]) addField('학위', statusMatch[1].trim());
    const period = parts[1] ?? datedSchool?.[1];
    if (period) addField('기간', period.trim());
    if (fields.length === 0) return null;
    return {
      id: createId('entry'),
      title: institution,
      fields,
      rawMarkdown: rawLine.trim(),
      sourceRefs: [ref],
    };
  };

  const addEducationDetail = (content: string, rawLine: string): boolean => {
    if (!currentEducationEntry) return false;
    const ref = sourceRef(file, sourceLabel, headingStack);
    const statusMatch = content.match(/\(([^)]+)\)\s*$/);
    const prefix = content.replace(/\s*\([^)]*\)\s*$/, '').trim();
    const statusPattern = /졸업|중퇴|수료|재학|휴학|편입|졸업\s*예정|graduat|withdraw|complet/i;
    const addField = (label: string, value: string) => {
      const field = fieldWithSource(label, value, ref);
      if (field) currentEducationEntry!.fields.push(field);
    };
    if (prefix && !statusPattern.test(prefix)) addField('전공', prefix);
    if (statusMatch?.[1]) {
      const status = statusPattern.test(statusMatch[1])
        ? statusMatch[1].trim()
        : statusPattern.test(prefix)
          ? content
          : statusMatch[1].trim();
      addField('학위', status);
    } else if (statusPattern.test(content)) {
      addField('학위', content);
    } else {
      addField('학력 상세', content);
    }
    currentEducationEntry.rawMarkdown = [currentEducationEntry.rawMarkdown, rawLine.trim()].filter(Boolean).join('\n');
    currentEducationEntry.sourceRefs = uniqueRefs([...currentEducationEntry.sourceRefs, ref]);
    return true;
  };

  const startEntry = (title = currentEntryTitle) => {
    currentEntry = {
      title: title.trim() || currentSectionTitle,
      rawLines: [],
      fields: [],
      sourceRefs: [],
      headingPath: [...headingStack],
      pendingField: null,
    };
  };

  const ensureEntry = () => {
    if (!currentEntry) startEntry();
    return currentEntry as MutableEntry;
  };

  for (const line of lines) {
    const headingMatch = line.match(/^\s*(#{1,6})\s+(.+?)\s*#*\s*$/);
    if (headingMatch) {
      flushEntry();
      currentEducationEntry = null;
      const level = headingMatch[1].length;
      const heading = plainText(headingMatch[2]);
      headingStack.length = level - 1;
      headingStack[level - 1] = heading;

      if (level === 1) {
        if (hasSeenDocumentTitle) {
          currentSection = 'unclassified';
          currentSectionTitle = heading;
          currentEntryTitle = heading;
        }
        hasSeenDocumentTitle = true;
        continue;
      }

      const mappedSection = sectionForHeading(heading);
      if (level === 2 && !mappedSection) {
        currentSection = 'unclassified';
        currentSectionTitle = heading;
        currentEntryTitle = heading;
        continue;
      }
      if (mappedSection && (level <= 2 || mappedSection !== currentSection || currentSection === 'unclassified')) {
        currentSection = mappedSection;
        currentSectionTitle = heading;
        currentEntryTitle = mappedSection === 'profile' ? '프로필' : heading;
        continue;
      }

      currentEntryTitle = heading;
      continue;
    }

    const educationBullet = currentSection === 'education'
      ? line.match(/^(\s*)(?:[-*+]\s+|\d+[.)]\s+)(.+?)\s*$/)
      : null;
    if (educationBullet) {
      const indentation = educationBullet[1].length;
      const content = plainText(educationBullet[2]);
      if (indentation === 0) {
        const educationEntry = createEducationEntry(content, line);
        if (educationEntry) {
          flushEntry();
          currentEducationEntry = educationEntry;
          sections.set('education', [...(sections.get('education') ?? []), educationEntry]);
          continue;
        }
        currentEducationEntry = null;
      } else if (addEducationDetail(content, line)) {
        continue;
      }
    }

    const entry = ensureEntry();
    entry.rawLines.push(line);
    const ref = sourceRef(file, sourceLabel, headingStack);
    entry.sourceRefs.push(ref);

    const keyValue = parseKeyValue(line);
    if (keyValue) {
      flushPending(entry);
      if (!keyValue.value) {
        entry.pendingField = newField(keyValue.label, '', ref);
        continue;
      }
      const field = fieldWithSource(keyValue.label, keyValue.value, ref);
      if (field) entry.fields.push(field);
      continue;
    }

    const content = plainText(line.replace(/^\s*(?:[-*+]\s+|\d+[.)]\s+|>\s*)/, ''));
    if (!content || isTemplate(content)) continue;
    if (entry.pendingField) {
      entry.pendingField.value = [entry.pendingField.value, content].filter(Boolean).join('\n');
      entry.pendingField.sourceRefs.push(ref);
      continue;
    }

    const inferredLabel = currentSection === 'profile' || currentSection === 'selfIntroduction'
      ? '소개글'
      : currentSection === 'skills'
        ? '기술'
        : currentSection === 'career'
          ? '수행 업무'
          : currentSection === 'education'
            ? '학력 상세'
            : currentSection === 'projects' || currentSection === 'experience'
              ? '상세 내용'
              : '원문 내용';
    const inferred = fieldWithSource(inferredLabel, content, ref);
    if (inferred) entry.fields.push(inferred);
  }
  flushEntry();

  return [...sections.entries()].map(([sectionId, entries]) => {
    const refs = uniqueRefs(entries.flatMap((entry) => entry.sourceRefs));
    return {
      id: createId('variant'),
      sectionId,
      label: `${sourceLabel} · ${sectionLabel(sectionId)}`,
      entries,
      sourceRefs: refs,
      origin: 'imported',
    };
  });
}

function normForCompare(value: string): string {
  return normalizeValue(value).replace(/\s+/g, ' ');
}

function normEntryTitle(value: string): string {
  return normForCompare(value
    .normalize('NFC')
    .replace(/\[[^\]]+\]/g, ' ')
    .replace(/^\s*\d{1,3}\s*[.)-]\s*/, '')
    .replace(/\([^)]*\)/g, ' '))
    .toLocaleLowerCase('ko-KR');
}

function sourceIdentityForEntry(entry: ResumeEntry): string {
  const refs = uniqueRefs([...entry.sourceRefs, ...entry.fields.flatMap((field) => field.sourceRefs)]);
  if (refs.length === 0) return `entry:${entry.id}`;
  return [...new Set(refs.map((ref) => `${ref.sourceLabel}\u0000${ref.fileName}\u0000${ref.modifiedAt}`))].sort().join('\u0001');
}

function mergeEntryFields(entries: ResumeEntry[], sectionId: ResumeSectionId, conflicts: FieldConflict[]): ResumeEntry[] {
  const sourceTitleCounts = new Map<string, number>();
  const sourceTitlePeriodCounts = new Map<string, number>();
  const preparedBase = entries.map((entry) => {
    const titleKey = normEntryTitle(entry.title);
    const sourceIdentity = sourceIdentityForEntry(entry);
    const period = sectionId === 'career' ? entry.fields.find((field) => field.key === 'period')?.value.trim() ?? '' : '';
    const sourceTitleKey = `${sourceIdentity}\u0000${titleKey}`;
    const sourceTitlePeriodKey = `${sourceTitleKey}\u0000${normForCompare(period)}`;
    sourceTitleCounts.set(sourceTitleKey, (sourceTitleCounts.get(sourceTitleKey) ?? 0) + 1);
    if (period) sourceTitlePeriodCounts.set(sourceTitlePeriodKey, (sourceTitlePeriodCounts.get(sourceTitlePeriodKey) ?? 0) + 1);
    return { entry, titleKey, sourceIdentity, period, sourceTitleKey, sourceTitlePeriodKey };
  });
  const repeatedTitles = new Set(preparedBase.filter((item) => sourceTitleCounts.get(item.sourceTitleKey)! > 1).map((item) => item.titleKey));
  const ambiguousCareerPeriods = new Set(preparedBase
    .filter((item) => item.period && sourceTitlePeriodCounts.get(item.sourceTitlePeriodKey)! > 1)
    .map((item) => `${item.titleKey}\u0000${normForCompare(item.period)}`));
  const occurrenceBySourceAndTitle = new Map<string, number>();
  const prepared = preparedBase.map((item) => {
    const { entry, titleKey, sourceIdentity, period, sourceTitleKey, sourceTitlePeriodKey } = item;
    const occurrenceKey = sectionId === 'career' && period ? sourceTitlePeriodKey : sourceTitleKey;
    const occurrence = occurrenceBySourceAndTitle.get(occurrenceKey) ?? 0;
    occurrenceBySourceAndTitle.set(occurrenceKey, occurrence + 1);
    let slotIdentity = `${titleKey}\u0000${occurrence}`;
    if (sectionId === 'career') {
      if (period) {
        const normalizedPeriod = normForCompare(period);
        slotIdentity = ambiguousCareerPeriods.has(`${titleKey}\u0000${normalizedPeriod}`)
          ? `${titleKey}\u0000period:${normalizedPeriod}\u0000${sourceIdentity}\u0000${occurrence}`
          : `${titleKey}\u0000period:${normalizedPeriod}`;
      } else {
        slotIdentity = repeatedTitles.has(titleKey)
          ? `${titleKey}\u0000no-period:${sourceIdentity}\u0000${entry.id}`
          : `${titleKey}\u0000no-period`;
      }
    }
    return { ...item, occurrence, slotKey: slotIdentity };
  });
  const maxOccurrenceByTitle = new Map<string, number>();
  for (const item of prepared) {
    maxOccurrenceByTitle.set(item.titleKey, Math.max(maxOccurrenceByTitle.get(item.titleKey) ?? 0, item.occurrence + 1));
  }

  const mergedBySlot = new Map<string, ResumeEntry>();
  const output: ResumeEntry[] = [];

  for (const item of prepared) {
    const { entry, titleKey, occurrence: entryOccurrence, slotKey } = item;
    let merged = mergedBySlot.get(slotKey);
    if (!merged) {
      merged = { ...entry, id: createId('entry'), fields: [], sourceRefs: [...entry.sourceRefs] };
      mergedBySlot.set(slotKey, merged);
      output.push(merged);
    } else {
      merged.sourceRefs = uniqueRefs([...merged.sourceRefs, ...entry.sourceRefs]);
      if (entry.rawMarkdown && !merged.rawMarkdown.includes(entry.rawMarkdown)) {
        merged.rawMarkdown = [merged.rawMarkdown, entry.rawMarkdown].filter(Boolean).join('\n\n---\n\n');
      }
    }

    const keyOccurrence = new Map<string, number>();
    for (const field of entry.fields) {
      const fieldOccurrence = keyOccurrence.get(field.key) ?? 0;
      keyOccurrence.set(field.key, fieldOccurrence + 1);
      const targetField = merged.fields.find((candidate, index) => candidate.key === field.key &&
        merged!.fields.slice(0, index + 1).filter((previous) => previous.key === field.key).length === fieldOccurrence + 1);
      const normalizedValue = normForCompare(field.value);

      if (!targetField) {
        merged.fields.push({ ...field, id: createId('field'), sourceRefs: [...field.sourceRefs] });
      } else {
        const previousRefs = [...targetField.sourceRefs];
        targetField.sourceRefs = uniqueRefs([...targetField.sourceRefs, ...field.sourceRefs]);
        if (targetField.value !== field.value) {
          const careerPeriod = sectionId === 'career' ? entry.fields.find((field) => field.key === 'period')?.value.trim() : undefined;
          const conflictTitle = careerPeriod
            ? `${entry.title} · ${careerPeriod}`
            : (maxOccurrenceByTitle.get(titleKey) ?? 0) > 1
              ? `${entry.title} · ${entryOccurrence + 1}번째`
              : entry.title;
          const existingConflict = conflicts.find((conflict) => conflict.sectionId === sectionId &&
            conflict.entryTitle === conflictTitle && conflict.fieldKey === field.key);
          const distinct = existingConflict?.values.some((item) => normForCompare(item.value) === normalizedValue);
          if (!distinct) {
            if (existingConflict) existingConflict.values.push({ value: field.value, sourceRefs: field.sourceRefs, variantId: field.id });
            else conflicts.push({
              sectionId,
              entryTitle: conflictTitle,
              fieldKey: field.key,
              values: [
                { value: targetField.value, sourceRefs: previousRefs, variantId: targetField.id },
                { value: field.value, sourceRefs: field.sourceRefs, variantId: field.id },
              ],
            });
          }
        }
      }
    }
  }

  return output;
}

export async function importMarkdownFiles(files: File[], sourceLabels: string[] = []): Promise<ImportPreview> {
  const variants: SectionVariant[] = [];
  const sourceOrder: SourceRef[] = [];
  const documents: ImportPreview['documents'] = [];

  for (const [index, file] of files.entries()) {
    const sourceLabel = sourceLabels[index] || (file as ImportableFile).sourceLabel || file.name;
    const rawMarkdown = (await file.text()).replace(/^\uFEFF/, '');
    const source = sourceRef(file, sourceLabel, []);
    sourceOrder.push(source);
    documents.push({ sourceRef: source, rawMarkdown });
    const parsed = await parseFile(new File([rawMarkdown], file.name, { lastModified: file.lastModified }), sourceLabel);
    variants.push(...parsed);
  }

  const duplicateCandidates: ImportPreview['duplicateCandidates'] = [];
  for (let first = 0; first < variants.length; first += 1) {
    for (let second = first + 1; second < variants.length; second += 1) {
      const a = variants[first];
      const b = variants[second];
      if (a.sectionId !== b.sectionId) continue;
      const aContent = a.entries.map((entry) => `${normEntryTitle(entry.title)}:${entry.fields.map((field) => normForCompare(field.value)).join('|')}`).join('\n');
      const bContent = b.entries.map((entry) => `${normEntryTitle(entry.title)}:${entry.fields.map((field) => normForCompare(field.value)).join('|')}`).join('\n');
      if (aContent && aContent === bContent) duplicateCandidates.push({ firstVariantId: a.id, secondVariantId: b.id });
    }
  }

  const conflicts: FieldConflict[] = [];
  const bySection = new Map<ResumeSectionId, SectionVariant[]>();
  for (const variant of variants) bySection.set(variant.sectionId, [...(bySection.get(variant.sectionId) ?? []), variant]);
  for (const [sectionId, sectionVariants] of bySection) {
    const mergeableEntries = sectionVariants.flatMap((variant) => variant.entries.map((entry) => ({ ...entry, sourceRefs: entry.sourceRefs.map((ref) => ({ ...ref, headingPath: [...ref.headingPath] })) })));
    mergeEntryFields(mergeableEntries, sectionId, conflicts);
  }

  return { variants, duplicateCandidates, conflicts, sourceOrder, documents };
}

export function createInitialPreset(
  preview: ImportPreview,
  siteUrlOverrides: Partial<Record<SiteId, string>> = {},
): ResumeWorkspace {
  const conflicts = [...preview.conflicts];
  const mergedVariants: SectionVariant[] = [];
  const sectionIds = [...new Set(preview.variants.map((variant) => variant.sectionId))];

  for (const sectionId of sectionIds) {
    const sectionVariants = preview.variants.filter((variant) => variant.sectionId === sectionId);
    const mergedEntries = mergeEntryFields(sectionVariants.flatMap((variant) => variant.entries), sectionId, conflicts);
    mergedVariants.push({
      id: createId('variant'),
      sectionId,
      label: `기본안 · ${sectionLabel(sectionId)}`,
      entries: mergedEntries,
      sourceRefs: uniqueRefs(sectionVariants.flatMap((variant) => variant.sourceRefs)),
      origin: 'merged',
    });
  }

  const defaultPreset: ProfilePreset = {
    id: createId('preset'),
    name: '기본안',
    sectionVariantIds: Object.fromEntries(mergedVariants.map((variant) => [variant.sectionId, variant.id])),
  };
  return {
    schemaVersion: 1,
    updatedAt: Date.now(),
    variants: [...preview.variants, ...mergedVariants],
    presets: [defaultPreset],
    activePresetId: defaultPreset.id,
    sites: createDefaultSiteConfigs(defaultPreset.id, sectionIds.filter((sectionId) => sectionId !== 'unclassified'), siteUrlOverrides),
    extensionId: '',
    syncHistory: [],
    sourceDocuments: preview.documents,
    importReview: {
      duplicateCandidates: preview.duplicateCandidates,
      conflicts: uniqueConflicts(conflicts),
      sourceOrder: preview.sourceOrder,
    },
  };
}

function uniqueConflicts(conflicts: FieldConflict[]): FieldConflict[] {
  const unique = new Map<string, FieldConflict>();
  for (const conflict of conflicts) {
    const key = `${conflict.sectionId}|${conflict.entryTitle}|${conflict.fieldKey}`;
    const existing = unique.get(key);
    if (!existing) unique.set(key, conflict);
    else {
      const values = [...existing.values];
      for (const value of conflict.values) {
        if (!values.some((item) => normForCompare(item.value) === normForCompare(value.value))) values.push(value);
      }
      existing.values = values;
    }
  }
  return [...unique.values()];
}
