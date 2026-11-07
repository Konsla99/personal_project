import { describe, expect, it } from 'vitest';
import type { ResumeWorkspace, ResumeSectionId, SectionVariant } from '../../src/features/profile/model';
import { createDefaultSiteConfigs } from '../../src/features/sites/catalog';
import { createSyncRequest, syncPayloadMatches } from '../../src/features/sync/protocol';

function sectionVariant(sectionId: ResumeSectionId, period: string): SectionVariant {
  const fieldId = `${sectionId}-period`;
  const entryId = `${sectionId}-entry`;
  return {
    id: `${sectionId}-variant`,
    sectionId,
    label: sectionId,
    entries: [{
      id: entryId,
      title: sectionId,
      fields: [{ id: fieldId, key: 'period', label: '기간', value: period, sourceRefs: [] }],
      rawMarkdown: '',
      sourceRefs: [],
    }],
    sourceRefs: [],
    origin: 'user',
  };
}

function workspace(): ResumeWorkspace {
  const career = sectionVariant('career', '2020.01 - 2021.01');
  const education = sectionVariant('education', '2016.03 - 2020.02');
  const preset = {
    id: 'preset-1',
    name: '기본안',
    sectionVariantIds: { career: career.id, education: education.id },
  };
  return {
    schemaVersion: 1,
    updatedAt: 1,
    variants: [career, education],
    presets: [preset],
    activePresetId: preset.id,
    sites: createDefaultSiteConfigs(preset.id, ['career', 'education']),
    extensionId: '',
    syncHistory: [],
    sourceDocuments: [],
    importReview: { duplicateCandidates: [], conflicts: [], sourceOrder: [] },
  };
}

describe('section-specific site field mappings', () => {
  it('uses a different target label for career and education periods', () => {
    const profile = workspace();
    profile.sites.jobkorea.fieldMappings['education:period'] = '재학 기간';
    const fields = createSyncRequest(profile, 'jobkorea', 'inspect').sections
      .flatMap((section) => section.entries.flatMap((entry) => entry.fields.map((field) => ({
        sectionId: section.sectionId,
        targetLabel: field.targetLabel,
      }))));

    expect(fields).toEqual([
      { sectionId: 'career', targetLabel: '근무 기간' },
      { sectionId: 'education', targetLabel: '재학 기간' },
    ]);
  });

  it('leaves education period unmapped by default instead of reusing a work-period label', () => {
    expect(workspace().sites.jobkorea.fieldMappings['education:period']).toBe('');
  });

  it('keeps legacy field-key mappings as the fallback for existing workspaces', () => {
    const profile = workspace();
    profile.sites.jobkorea.fieldMappings.period = '기존 기간 이름';
    delete profile.sites.jobkorea.fieldMappings['education:period'];

    const fields = createSyncRequest(profile, 'jobkorea', 'inspect').sections
      .flatMap((section) => section.entries.flatMap((entry) => entry.fields.map((field) => field.targetLabel)));

    expect(fields).toEqual(['기존 기간 이름', '기존 기간 이름']);
  });

  it('falls back to current occurrence order when a saved occurrence is out of range', () => {
    const profile = workspace();
    const career = profile.variants.find((variant) => variant.sectionId === 'career')!;
    career.entries.push({
      ...career.entries[0],
      id: 'career-entry-2',
      fields: career.entries[0].fields.map((field) => ({ ...field, id: 'career-period-2', value: '2022.01 - 2023.01' })),
    });
    profile.sites.jobkorea.fieldOccurrences = {
      [`${career.entries[0].id}:${career.entries[0].fields[0].id}`]: 9,
      [`career-entry-2:career-period-2`]: 2,
    };

    const occurrences = createSyncRequest(profile, 'jobkorea', 'inspect').sections
      .filter((section) => section.sectionId === 'career')
      .flatMap((section) => section.entries.flatMap((entry) => entry.fields.map((field) => field.targetOccurrence)));

    expect(occurrences).toEqual([1, 2]);
  });

  it('matches reviewed resume payload while ignoring request and inspection metadata', () => {
    const inspected = createSyncRequest(workspace(), 'jobkorea', 'inspect');
    const apply = { ...inspected, requestId: 'new-request', mode: 'apply' as const, tabId: 4, inspectionId: 'inspection-1' };
    const changed = {
      ...apply,
      sections: apply.sections.map((section, sectionIndex) => sectionIndex === 0
        ? { ...section, entries: section.entries.map((entry, entryIndex) => entryIndex === 0
          ? { ...entry, fields: entry.fields.map((field, fieldIndex) => fieldIndex === 0 ? { ...field, value: '수정된 값' } : field) }
          : entry) }
        : section),
    };

    expect(syncPayloadMatches(inspected, apply)).toBe(true);
    expect(syncPayloadMatches(inspected, changed)).toBe(false);
  });
});
