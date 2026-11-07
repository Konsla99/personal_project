import { File as NodeFile } from 'node:buffer';
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest';
import { createInitialPreset, importMarkdownFiles } from '../../src/features/import/markdown-import';

function markdownFile(name: string, content: string): File {
  return new File([content], name, { lastModified: 1 });
}

beforeAll(() => vi.stubGlobal('File', NodeFile));
afterAll(() => vi.unstubAllGlobals());

describe('Markdown resume import', () => {
  it('keeps same-company career records separate and merges the matching periods across sources', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('career-primary.md', [
        '# Sample Resume',
        '## Work Experience',
        '### Acme',
        '- 기간: 2022.01 - 2022.06',
        '- 직급/역할: Intern',
        '### Acme',
        '- 기간: 2022.07 - 2023.01',
        '- 직급/역할: Contractor',
      ].join('\n')),
      markdownFile('career-secondary.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2022.01 - 2022.06',
        '- 직급/역할: Intern',
        '### Acme',
        '- 기간: 2022.07 - 2023.01',
        '- 직급/역할: Contractor',
      ].join('\n')),
    ], ['Primary source', 'Secondary source']);

    const workspace = createInitialPreset(preview);
    const preset = workspace.presets[0];
    const career = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.career);

    expect(career?.entries).toHaveLength(2);
    expect(career?.entries.map((entry) => entry.fields.find((field) => field.key === 'period')?.value))
      .toEqual(['2022.01 - 2022.06', '2022.07 - 2023.01']);
    expect(career?.entries.map((entry) => entry.fields.find((field) => field.key === 'organization')?.value))
      .toEqual(['Acme', 'Acme']);
    expect(career?.entries.map((entry) => entry.fields.find((field) => field.key === 'role')?.value))
      .toEqual(['Intern', 'Contractor']);
  });

  it('matches repeated company records by period instead of source order', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('career-primary.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2020.01 - 2021.01',
        '- 직급/역할: Engineer',
        '### Acme',
        '- 기간: 2023.01 - 2024.01',
        '- 직급/역할: Senior Engineer',
      ].join('\n')),
      markdownFile('career-secondary.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2023.01 - 2024.01',
        '- 부서: Research',
      ].join('\n')),
    ], ['Primary source', 'Secondary source']);

    const workspace = createInitialPreset(preview);
    const career = workspace.variants.find((variant) => variant.id === workspace.presets[0].sectionVariantIds.career);
    const records = career?.entries.map((entry) => ({
      period: entry.fields.find((field) => field.key === 'period')?.value,
      department: entry.fields.find((field) => field.key === 'department')?.value,
    }));

    expect(records).toEqual([
      { period: '2020.01 - 2021.01', department: undefined },
      { period: '2023.01 - 2024.01', department: 'Research' },
    ]);
  });

  it('merges school entries from both supported education layouts without duplicating schools', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('portfolio.md', [
        '# Sample Resume',
        '## 2. Education',
        '* **North University** (2020.03 - 2024.02)',
        '  - Computer Engineering (Bachelor graduation)',
        '* **East College** (2018.03 - 2020.02)',
        '  - Software Engineering (Withdrawal)',
      ].join('\n')),
      markdownFile('portfolio-ai.md', [
        '# Sample Resume',
        '## 3. Education',
        '**학력 작성 형식**: 학교명 / 전공 (상태) | 기간',
        '- North University / Computer Engineering (Graduated) | 2020.03 ~ 2024.02',
        '- East College / Software Engineering (Withdrawn) | 2018.03 ~ 2020.02',
      ].join('\n')),
    ], ['Primary source', 'Secondary source']);

    const workspace = createInitialPreset(preview);
    const preset = workspace.presets[0];
    const education = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.education);

    expect(education?.entries.map((entry) => entry.title)).toEqual(['North University', 'East College']);
    expect(education?.entries.map((entry) => entry.fields.find((field) => field.key === 'institution')?.value))
      .toEqual(['North University', 'East College']);
    expect(education?.entries.map((entry) => entry.fields.find((field) => field.key === 'major')?.value))
      .toEqual(['Computer Engineering', 'Software Engineering']);
    expect(education?.entries.map((entry) => entry.fields.find((field) => field.key === 'period')?.value))
      .toEqual(['2020.03 - 2024.02', '2018.03 - 2020.02']);
  });

  it('preserves an unknown section heading as unclassified instead of inventing a career entry', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('resume-with-unknown-section.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2022.01 - 2023.01',
        '- 직급/역할: Engineer',
        '## Hobbies',
        'Gardening',
      ].join('\n')),
    ], ['Synthetic source']);

    const workspace = createInitialPreset(preview);
    const preset = workspace.presets[0];
    const career = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.career);
    const unclassified = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.unclassified);

    expect(career?.entries.some((entry) => entry.title === 'Hobbies')).toBe(false);
    expect(unclassified?.entries.some((entry) => entry.title === 'Hobbies' && entry.rawMarkdown.includes('Gardening'))).toBe(true);
    expect(unclassified?.entries.flatMap((entry) => entry.fields).map((field) => field.value)).toContain('Gardening');
  });

  it('ends the previous section when an unexpected level-one heading appears', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('resume-with-unknown-h1.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2022.01 - 2023.01',
        '# Hobbies',
        'Gardening',
      ].join('\n')),
    ], ['Synthetic source']);

    const workspace = createInitialPreset(preview);
    const preset = workspace.presets[0];
    const career = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.career);
    const unclassified = workspace.variants.find((variant) => variant.id === preset.sectionVariantIds.unclassified);

    expect(career?.entries.flatMap((entry) => entry.fields).some((field) => field.value === 'Gardening')).toBe(false);
    expect(unclassified?.entries.some((entry) => entry.rawMarkdown.includes('Gardening'))).toBe(true);
  });

  it('retains Markdown link destinations for URL fields', async () => {
    const url = 'https://github.com/synthetic-profile';
    const preview = await importMarkdownFiles([
      markdownFile('profile-with-link.md', [
        '# Sample Resume',
        '## Profile',
        '- GitHub: [GitHub](' + url + ')',
      ].join('\n')),
    ], ['Synthetic source']);
    const github = preview.variants.flatMap((variant) => variant.entries)
      .flatMap((entry) => entry.fields)
      .find((field) => field.key === 'github');

    expect(github?.value).toBe(url);
  });

  it('retains Markdown link destinations when the GitHub label is Korean', async () => {
    const url = 'https://github.com/synthetic-profile';
    const preview = await importMarkdownFiles([
      markdownFile('profile-with-korean-link.md', [
        '# Sample Resume',
        '## Profile',
        '- 깃허브: [프로필](' + url + ')',
      ].join('\n')),
    ], ['Synthetic source']);
    const github = preview.variants.flatMap((variant) => variant.entries)
      .flatMap((entry) => entry.fields)
      .find((field) => field.key === 'github');

    expect(github?.value).toBe(url);
  });

  it('excludes structured education template prompts from fields while retaining their raw lines', async () => {
    const templateLine = '- 학교명을 입력해 주세요 / 전공을 입력해 주세요 (상태) | 기간을 입력해 주세요';
    const detailPrompt = '  - 전공을 입력해 주세요';
    const preview = await importMarkdownFiles([
      markdownFile('education-template.md', [
        '# Sample Resume',
        '## Education',
        templateLine,
        '- North University / Computer Engineering (Bachelor) | 2020.03 - 2024.02',
        detailPrompt,
      ].join('\n')),
    ], ['Synthetic source']);
    const education = preview.variants.find((variant) => variant.sectionId === 'education');
    const values = education?.entries.flatMap((entry) => entry.fields.map((field) => field.value)) ?? [];

    expect(values.some((value) => value.includes('입력해 주세요'))).toBe(false);
    expect(education?.entries.some((entry) => entry.rawMarkdown.includes('전공을 입력해 주세요'))).toBe(true);
  });

  it('keeps conflicting source alternatives and raw template text while excluding placeholders from fields', async () => {
    const primaryText = [
      '# Sample Resume',
      '## Career',
      '### Acme',
      '- 직급/역할: Engineer',
      '- 자기소개: 내용을 입력해 주세요',
    ].join('\n');
    const secondaryText = [
      '# Sample Resume',
      '## Career',
      '### Acme',
      '- 직급/역할: Lead Engineer',
    ].join('\n');
    const preview = await importMarkdownFiles([
      markdownFile('primary.md', primaryText),
      markdownFile('secondary.md', secondaryText),
    ], ['Primary source', 'Secondary source']);
    const workspace = createInitialPreset(preview);
    const primary = preview.variants.find((variant) => variant.sourceRefs[0]?.sourceLabel === 'Primary source');
    const primaryRole = primary?.entries.flatMap((entry) => entry.fields).find((field) => field.key === 'role');
    const primaryIntroduction = primary?.entries.flatMap((entry) => entry.fields).find((field) => field.value.includes('내용을 입력해 주세요'));
    const selectedCareer = workspace.variants.find((variant) => variant.id === workspace.presets[0].sectionVariantIds.career);
    const selectedRole = selectedCareer?.entries.flatMap((entry) => entry.fields).find((field) => field.key === 'role');
    const conflict = workspace.importReview.conflicts.find((item) => item.fieldKey === 'role');

    expect(primaryRole?.value).toBe('Engineer');
    expect(primaryIntroduction).toBeUndefined();
    expect(primary?.entries[0]?.rawMarkdown).toContain('내용을 입력해 주세요');
    expect(workspace.sourceDocuments.map((source) => source.rawMarkdown)).toEqual([primaryText, secondaryText]);
    expect(selectedRole?.value).toBe('Engineer');
    expect(conflict?.values.map((item) => item.value)).toEqual(['Engineer', 'Lead Engineer']);
    expect(preview.variants.some((variant) => variant.sourceRefs[0]?.sourceLabel === 'Secondary source')).toBe(true);
  });

  it('applies only HTTPS site URL overrides that match the configured site host', async () => {
    const preview = await importMarkdownFiles([
      markdownFile('synthetic-profile.md', [
        '# Sample Resume',
        '## Career',
        '### Acme',
        '- 기간: 2022.01 - 2023.01',
      ].join('\n')),
    ], ['Synthetic source']);
    const workspace = createInitialPreset(preview, {
      jobkorea: 'https://www.jobkorea.co.kr/User/Resume/Edit?RNo=fixture',
      saramin: 'http://www.saramin.co.kr/resume/edit',
      catch: 'https://unrelated.example/resume',
    });

    expect(workspace.sites.jobkorea.editUrl).toBe('https://www.jobkorea.co.kr/User/Resume/Edit?RNo=fixture');
    expect(workspace.sites.saramin.editUrl).toBe('https://www.saramin.co.kr/');
    expect(workspace.sites.catch.editUrl).toBe('https://www.catch.co.kr/');
  });
});
