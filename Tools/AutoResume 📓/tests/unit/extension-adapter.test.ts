import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const commonSource = readFileSync(resolve(process.cwd(), 'extension/src/adapters/common.js'), 'utf8');
const rememberSource = readFileSync(resolve(process.cwd(), 'extension/src/adapters/remember.js'), 'utf8');
const contentSource = readFileSync(resolve(process.cwd(), 'extension/src/content.js'), 'utf8');

interface AdapterResult {
  status: string;
  fieldResults: Array<{ status: string; message?: string }>;
}

interface CommonRuntime {
  run: (request: unknown, adapter: { policy: string; matchesPage: () => boolean; findEditorRoot?: () => Element | null }) => AdapterResult;
  hasVisibleLabeledControl: (labels: string[]) => boolean;
  findResumeEditorRoot?: (rootDocument: Document) => Element | null;
}

interface RememberAdapter {
  matchesPage: (href: string) => boolean;
}

function loadScript(source: string): void {
  new Function(source)();
}

function makeVisible(element: Element): void {
  Object.defineProperty(element, 'getClientRects', {
    configurable: true,
    value: () => [{ width: 120, height: 28 }],
  });
}

function request(fields: Array<Record<string, unknown>>, mode: 'inspect' | 'apply' = 'inspect') {
  return {
    mode,
    sections: [{
      sectionId: 'career',
      entries: [{ id: 'entry-1', title: 'Sample employer', fields }],
    }],
  };
}

function common(): CommonRuntime {
  return (globalThis as typeof globalThis & { AutoResumeCommon: CommonRuntime }).AutoResumeCommon;
}

function testAdapter() {
  return {
    policy: 'user-directed',
    matchesPage: () => true,
    findEditorRoot: () => document.querySelector('#resume-editor'),
  };
}

describe('browser extension field adapter', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    delete (globalThis as typeof globalThis & { AutoResumeCommon?: CommonRuntime }).AutoResumeCommon;
    delete (globalThis as typeof globalThis & { AutoResumeSiteAdapters?: { remember?: RememberAdapter } }).AutoResumeSiteAdapters;
    loadScript(commonSource);
  });

  afterEach(() => vi.unstubAllGlobals());

  it('ignores hidden controls when matching a visible field label', () => {
    document.body.innerHTML = `<form id="resume-editor">${[
      '<div hidden><label for="hidden-company">Company</label><input id="hidden-company"></div>',
      '<label for="visible-company">Company</label><input id="visible-company">',
    ].join('')}</form>`;
    const visibleControl = document.querySelector('#visible-company') as HTMLInputElement;
    makeVisible(visibleControl);

    const result = common().run(request([{
      id: 'field-1', key: 'organization', label: 'Company', targetLabel: 'Company', targetOccurrence: 1, targetCount: 1, value: 'North Labs',
    }]), testAdapter());

    expect(result.status).toBe('ready');
    expect(result.fieldResults[0].status).toBe('ready');
  });

  it('fills repeated labels in the user-selected screen order', () => {
    document.body.innerHTML = `<form id="resume-editor">${[
      '<label for="period-first">Period</label><input id="period-first">',
      '<label for="period-second">Period</label><input id="period-second">',
    ].join('')}</form>`;
    const controls = [...document.querySelectorAll('input')];
    controls.forEach(makeVisible);

    const result = common().run(request([
      { id: 'field-first', key: 'period', label: 'Period', targetLabel: 'Period', targetOccurrence: 2, targetCount: 2, value: '2023-2024' },
      { id: 'field-second', key: 'period', label: 'Period', targetLabel: 'Period', targetOccurrence: 1, targetCount: 2, value: '2021-2022' },
    ], 'apply'), testAdapter());

    expect(result.fieldResults.map((field) => field.status)).toEqual(['ready', 'ready']);
    expect((controls[0] as HTMLInputElement).value).toBe('2021-2022');
    expect((controls[1] as HTMLInputElement).value).toBe('2023-2024');
  });

  it('does not fill when repeated-field ordinals collide', () => {
    document.body.innerHTML = `<form id="resume-editor">${[
      '<label for="period-first">Period</label><input id="period-first">',
      '<label for="period-second">Period</label><input id="period-second">',
    ].join('')}</form>`;
    const controls = [...document.querySelectorAll('input')];
    controls.forEach(makeVisible);

    const result = common().run(request([
      { id: 'field-first', key: 'period', label: 'Period', targetLabel: 'Period', targetOccurrence: 1, targetCount: 2, value: '2023-2024' },
      { id: 'field-second', key: 'period', label: 'Period', targetOccurrence: 1, targetCount: 2, value: '2021-2022' },
    ], 'apply'), testAdapter());

    expect(result.fieldResults.map((field) => field.status)).toEqual(['unsupported', 'unsupported']);
    expect(controls.map((control) => (control as HTMLInputElement).value)).toEqual(['', '']);
  });

  it('blocks alias mappings that resolve two fields to the same input', () => {
    document.body.innerHTML = '<form id="resume-editor"><label for="email">이메일</label><input id="email" value="keep-existing"></form>';
    const control = document.querySelector('#email') as HTMLInputElement;
    makeVisible(control);

    const result = common().run(request([
      { id: 'field-korean-email', key: 'email', label: '이메일', targetLabel: '이메일', targetOccurrence: 1, targetCount: 1, value: 'first@example.test' },
      { id: 'field-english-email', key: 'custom:contact-email', label: 'Contact email', targetLabel: '이메일|Email', targetOccurrence: 1, targetCount: 1, value: 'second@example.test' },
    ], 'apply'), testAdapter());

    expect(result.fieldResults.map((field) => field.status)).toEqual(['unsupported', 'unsupported']);
    expect(control.value).toBe('keep-existing');
  });

  it('requires the inspected form fingerprint to remain unchanged before applying', () => {
    document.body.innerHTML = '<form id="resume-editor"><label for="resume-company">Company</label><input id="resume-company" value="Resume A"></form>';
    const control = document.querySelector('#resume-company') as HTMLInputElement;
    makeVisible(control);
    let messageListener: ((request: Record<string, unknown>, sender: unknown, sendResponse: (response: unknown) => void) => boolean) | undefined;
    vi.stubGlobal('chrome', { runtime: { onMessage: { addListener(callback: typeof messageListener) { messageListener = callback; } } } });
    vi.stubGlobal('AutoResumeSiteAdapters', {
      jobkorea: { policy: 'user-directed', matchesPage: () => true, findEditorRoot: () => document.querySelector('#resume-editor') },
    });
    loadScript(contentSource);

    const inspectionRequest = {
      ...request([{ id: 'field-company', key: 'organization', label: 'Company', targetLabel: 'Company', targetOccurrence: 1, targetCount: 1, value: 'Proposed Company' }]),
      type: 'autoresume.sync',
      inspectionId: 'inspection-a',
      siteId: 'jobkorea',
    };
    let inspectionResponse: { status?: string } = {};
    messageListener?.(inspectionRequest, {}, (response) => { inspectionResponse = response as { status?: string }; });
    expect(inspectionResponse.status).toBe('ready');

    control.value = 'Resume B';
    let applyResponse: { status?: string } = {};
    messageListener?.({ ...inspectionRequest, mode: 'apply' }, {}, (response) => { applyResponse = response as { status?: string }; });

    expect(applyResponse.status).toBe('manual-step');
    expect(control.value).toBe('Resume B');
  });

  it('accepts only Remember root profile pages with a visible resume-field fingerprint', () => {
    document.body.innerHTML = [
      '<form id="remember-editor">',
      '<label for="work-company">회사명</label><input id="work-company">',
      '<label for="work-period">재직 기간</label><input id="work-period">',
      '</form>',
    ].join('');
    document.querySelectorAll('input').forEach(makeVisible);
    loadScript(rememberSource);
    const adapter = (globalThis as typeof globalThis & { AutoResumeSiteAdapters: { remember: RememberAdapter } }).AutoResumeSiteAdapters.remember;

    expect(adapter.matchesPage('https://profile.rememberapp.co.kr/')).toBe(true);
    expect(adapter.matchesPage('https://profile.rememberapp.co.kr/settings')).toBe(false);
  });

  it('does not write to a matching label outside the identified resume editor', () => {
    document.body.innerHTML = [
      '<form id="resume-editor">',
      '<label for="resume-company">회사명</label><input id="resume-company">',
      '<label for="resume-period">재직 기간</label><input id="resume-period">',
      '</form>',
      '<form id="unrelated-login">',
      '<label for="login-email">이메일</label><input id="login-email" value="keep-existing">',
      '</form>',
    ].join('');
    document.querySelectorAll('input').forEach(makeVisible);

    const findEditorRoot = common().findResumeEditorRoot;
    expect(findEditorRoot).toBeTypeOf('function');
    expect(findEditorRoot?.(document)).toBe(document.querySelector('#resume-editor'));
    const result = common().run(request([{
      id: 'field-email', key: 'email', label: '이메일', targetLabel: '이메일', targetOccurrence: 1, targetCount: 1, value: 'candidate@example.com',
    }], 'apply'), {
      policy: 'user-directed',
      matchesPage: () => true,
      findEditorRoot: () => findEditorRoot?.(document) ?? null,
    });

    expect(result.fieldResults[0].status).toBe('unsupported');
    expect((document.querySelector('#login-email') as HTMLInputElement).value).toBe('keep-existing');
  });

  it('rejects ambiguous pages with multiple resume-form candidates', () => {
    document.body.innerHTML = [1, 2].map((index) => [
      `<form id="resume-editor-${index}">`,
      `<label for="company-${index}">회사명</label><input id="company-${index}">`,
      `<label for="period-${index}">재직 기간</label><input id="period-${index}">`,
      '</form>',
    ].join('')).join('');
    document.querySelectorAll('input').forEach(makeVisible);

    const findEditorRoot = common().findResumeEditorRoot;
    expect(findEditorRoot).toBeTypeOf('function');
    expect(findEditorRoot?.(document)).toBeNull();
  });

  it('preserves existing native input values when a resume value has an incompatible format', () => {
    document.body.innerHTML = [
      '<form id="resume-editor">',
      '<label for="date-period">Date period</label><input id="date-period" type="date" value="2020-01-01">',
      '<label for="month-period">Month period</label><input id="month-period" type="month" value="2020-01">',
      '<label for="years-count">Years</label><input id="years-count" type="number" value="6">',
      '</form>',
    ].join('');
    document.querySelectorAll('input').forEach(makeVisible);
    const fields = [
      { id: 'field-date', key: 'period', label: 'Date period', targetLabel: 'Date period', targetOccurrence: 1, targetCount: 1, value: '2022.01 - 2023.01' },
      { id: 'field-month', key: 'period', label: 'Month period', targetLabel: 'Month period', targetOccurrence: 1, targetCount: 1, value: '2022.01 - 2023.01' },
      { id: 'field-years', key: 'custom:years', label: 'Years', targetLabel: 'Years', targetOccurrence: 1, targetCount: 1, value: 'six' },
    ];

    const result = common().run(request(fields, 'apply'), testAdapter());

    expect(result.fieldResults.map((field) => field.status)).toEqual(['validation-error', 'validation-error', 'validation-error']);
    expect([...document.querySelectorAll('input')].map((input) => (input as HTMLInputElement).value))
      .toEqual(['2020-01-01', '2020-01', '6']);
  });
});
