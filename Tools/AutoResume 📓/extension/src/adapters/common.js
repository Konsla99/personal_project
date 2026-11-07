(() => {
  const normalize = (value) => String(value ?? '').normalize('NFC').toLocaleLowerCase('ko-KR').replace(/[^\p{L}\p{N}]/gu, '');
  const CONTROL_SELECTOR = 'input:not([type="hidden"]):not([type="password"]):not([type="submit"]):not([type="button"]):not([type="reset"]):not([type="file"]), textarea, select';
  const SUPPORTED_INPUT_TYPES = new Set(['text', 'search', 'tel', 'email', 'url', 'date', 'month', 'week', 'time', 'datetime-local', 'number']);
  const RESUME_MARKER_GROUPS = [
    ['회사명', '회사', '기업명', '소속'],
    ['재직 기간', '근무 기간', '수행 기간', '기간'],
    ['학교명', '학교', '전공'],
    ['담당 업무', '담당업무', '주요 업무', '수행 업무'],
    ['자기소개', '자기소개서'],
    ['프로젝트명', '프로젝트 목적'],
  ];

  function labelsFor(control, root = document) {
    const labels = [];
    const own = control.getAttribute('aria-label');
    const placeholder = control.getAttribute('placeholder');
    if (own) labels.push(own);
    if (placeholder) labels.push(placeholder);
    if (control.id) {
      for (const label of root.querySelectorAll('label[for]')) {
        if (label.getAttribute('for') === control.id) labels.push(label.textContent ?? '');
      }
    }
    const wrappingLabel = control.closest('label');
    if (wrappingLabel) labels.push(wrappingLabel.textContent ?? '');
    return [...new Set(labels.map(normalize).filter(Boolean))];
  }

  function isVisibleEnabled(control) {
    if (!(control instanceof HTMLElement) || !control.isConnected || control.matches(':disabled') || control.readOnly) return false;
    for (let parent = control; parent instanceof HTMLElement; parent = parent.parentElement) {
      if (parent.hidden || parent.hasAttribute('inert') || parent.getAttribute('aria-hidden') === 'true') return false;
      const style = getComputedStyle(parent);
      if (style.display === 'none' || style.visibility === 'hidden' || style.visibility === 'collapse' || style.opacity === '0') return false;
    }
    return [...control.getClientRects()].some((rect) => rect.width > 0 && rect.height > 0);
  }

  function visibleControls(root = document) {
    return [...root.querySelectorAll(CONTROL_SELECTOR)].filter((element) => {
      if (!(element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement || element instanceof HTMLSelectElement)) return false;
      if (element instanceof HTMLInputElement && !SUPPORTED_INPUT_TYPES.has(element.type)) return false;
      return isVisibleEnabled(element);
    });
  }

  function hasVisibleLabeledControl(labels, root = document) {
    const aliases = labels.map(normalize).filter(Boolean);
    return visibleControls(root).some((control) => labelsFor(control, root).some((label) => aliases.includes(label)));
  }

  function findResumeEditorRoot(rootDocument = document) {
    const candidates = [...rootDocument.querySelectorAll('form, [role="form"]')];
    const matching = candidates.filter((candidate) =>
      RESUME_MARKER_GROUPS.filter((group) => hasVisibleLabeledControl(group, candidate)).length >= 2,
    );
    const mostSpecific = matching.filter((candidate) =>
      !matching.some((other) => other !== candidate && candidate.contains(other)),
    );
    return mostSpecific.length === 1 ? mostSpecific[0] : null;
  }

  function editorFingerprint(root) {
    if (!(root instanceof Element) || !document.contains(root)) return '';
    return JSON.stringify(visibleControls(root).map((control) => ({
      tag: control.tagName,
      type: control instanceof HTMLInputElement ? control.type : '',
      name: control.getAttribute('name') ?? '',
      id: control.id,
      labels: labelsFor(control, root).sort(),
      value: control.value,
    })));
  }

  function findControl(targetLabel, targetOccurrence, targetCount, root) {
    const aliases = String(targetLabel ?? '').split('|').map(normalize).filter(Boolean);
    if (!aliases.length) return { control: null, reason: '대상 필드명이 비어 있습니다.' };
    const controls = visibleControls(root);
    const matches = controls.filter((control) => labelsFor(control, root).some((label) => aliases.includes(label)));
    if (matches.length === 0) return { control: null, reason: '레이블이 일치하는 입력란을 찾지 못했습니다.' };
    if (targetCount !== undefined && targetCount !== matches.length) {
      return { control: null, reason: `화면 입력란은 ${matches.length}개지만 매핑 예상 개수는 ${targetCount}개입니다.` };
    }
    if (matches.length > 1 && !Number.isInteger(targetOccurrence)) {
      return { control: null, reason: `같은 레이블의 입력란이 ${matches.length}개라 순서 지정이 필요합니다.` };
    }
    const occurrence = targetOccurrence ?? 1;
    if (!Number.isInteger(occurrence) || occurrence < 1 || occurrence > matches.length) {
      return { control: null, reason: '대상 입력란 순서가 화면 입력란 개수와 맞지 않습니다.' };
    }
    return { control: matches[occurrence - 1], reason: '' };
  }

  function isValidDate(value) {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
    if (!match) return false;
    const [, yearText, monthText, dayText] = match;
    const date = new Date(Date.UTC(Number(yearText), Number(monthText) - 1, Number(dayText)));
    return date.getUTCFullYear() === Number(yearText) && date.getUTCMonth() + 1 === Number(monthText) && date.getUTCDate() === Number(dayText);
  }

  function isValidTime(value) {
    return /^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.\d{1,3})?)?$/.test(value);
  }

  function validateValue(control, value) {
    if (control.matches(':disabled') || control.readOnly) return '입력란이 비활성화되었거나 읽기 전용입니다.';
    if (typeof control.maxLength === 'number' && control.maxLength >= 0 && value.length > control.maxLength) {
      return `허용 길이 ${control.maxLength}자를 초과합니다. 값을 줄인 뒤 다시 시도하세요.`;
    }
    if (control instanceof HTMLInputElement && control.type === 'email' && value && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
      return '이메일 형식과 일치하지 않습니다.';
    }
    if (control instanceof HTMLInputElement && control.type === 'url' && value) {
      try {
        new URL(value);
      } catch {
        return '전체 URL 형식으로 입력해야 합니다.';
      }
    }
    if (control instanceof HTMLInputElement && control.type === 'date' && !isValidDate(value)) {
      return '날짜 입력란에는 YYYY-MM-DD 형식의 단일 날짜만 입력할 수 있습니다.';
    }
    if (control instanceof HTMLInputElement && control.type === 'month' && !/^\d{4}-(?:0[1-9]|1[0-2])$/.test(value)) {
      return '월 입력란에는 YYYY-MM 형식의 값을 입력해야 합니다.';
    }
    if (control instanceof HTMLInputElement && control.type === 'week' && !/^\d{4}-W(?:0[1-9]|[1-4]\d|5[0-3])$/.test(value)) {
      return '주 입력란에는 YYYY-Www 형식의 값을 입력해야 합니다.';
    }
    if (control instanceof HTMLInputElement && control.type === 'time' && !isValidTime(value)) {
      return '시간 입력란 형식과 일치하지 않습니다.';
    }
    if (control instanceof HTMLInputElement && control.type === 'datetime-local') {
      const [datePart, timePart] = value.split('T');
      if (!datePart || !timePart || !isValidDate(datePart) || !isValidTime(timePart)) {
        return '날짜와 시간 입력란 형식과 일치하지 않습니다.';
      }
    }
    if (control instanceof HTMLInputElement && control.type === 'number' &&
      (!value.trim() || !Number.isFinite(Number(value)))) {
      return '숫자 입력란에는 숫자만 입력할 수 있습니다.';
    }
    if (control instanceof HTMLSelectElement && value) {
      const option = [...control.options].find((item) => normalize(item.label || item.textContent || item.value) === normalize(value));
      if (!option) return '선택 목록에서 같은 값을 찾지 못했습니다.';
    }
    return '';
  }

  function setControlValue(control, value) {
    const previousValue = control.value;
    let acceptedValue = value;
    if (control instanceof HTMLSelectElement) {
      const option = [...control.options].find((item) => normalize(item.label || item.textContent || item.value) === normalize(value));
      if (!option) return false;
      control.value = option.value;
      acceptedValue = option.value;
    } else {
      const prototype = control instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
      const setter = Object.getOwnPropertyDescriptor(prototype, 'value')?.set;
      if (setter) setter.call(control, value);
      else control.value = value;
    }
    if (control.value !== acceptedValue) {
      if (control instanceof HTMLSelectElement) control.value = previousValue;
      else {
        const prototype = control instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
        const setter = Object.getOwnPropertyDescriptor(prototype, 'value')?.set;
        if (setter) setter.call(control, previousValue);
        else control.value = previousValue;
      }
      return false;
    }
    control.dispatchEvent(new Event('input', { bubbles: true }));
    control.dispatchEvent(new Event('change', { bubbles: true }));
    return true;
  }

  function flattenFields(sections) {
    return (Array.isArray(sections) ? sections : []).flatMap((section) =>
      (Array.isArray(section.entries) ? section.entries : []).flatMap((entry) =>
        (Array.isArray(entry.fields) ? entry.fields : []).map((field) => ({
          sectionId: section.sectionId,
          entryId: entry.id,
          fieldId: field.id,
          fieldKey: field.key,
          targetLabel: field.targetLabel,
          targetOccurrence: field.targetOccurrence,
          targetCount: field.targetCount,
          proposedValue: field.value,
        })),
      ),
    );
  }

  function invalidOccurrenceFields(fields) {
    const groups = new Map();
    for (const field of fields) {
      const label = normalize(field.targetLabel);
      if (!label || !String(field.proposedValue ?? '').trim()) continue;
      groups.set(label, [...(groups.get(label) ?? []), field]);
    }
    const invalid = new Set();
    for (const group of groups.values()) {
      const expected = group.length;
      const occurrences = group.map((field) => field.targetOccurrence);
      const valid = group.every((field) => field.targetCount === expected && Number.isInteger(field.targetOccurrence)) &&
        new Set(occurrences).size === expected && occurrences.every((occurrence) => occurrence >= 1 && occurrence <= expected);
      if (!valid) group.forEach((field) => invalid.add(field.fieldId));
    }
    return invalid;
  }

  function createResults(fields, mode, root) {
    const invalidOccurrences = invalidOccurrenceFields(fields);
    const resolvedFields = fields.map((field, index) => {
      if (!String(field.proposedValue ?? '').trim()) return { field, index, status: 'skipped', message: '빈 값은 건너뛰었습니다.' };
      if (invalidOccurrences.has(field.fieldId)) return { field, index, status: 'unsupported', message: '반복 입력란의 순서 매핑이 겹치거나 개수와 맞지 않습니다.' };
      const { control, reason } = findControl(field.targetLabel, field.targetOccurrence, field.targetCount, root);
      return control
        ? { field, index, control, status: '', message: '' }
        : { field, index, status: 'unsupported', message: reason };
    });
    const fieldsByControl = new Map();
    for (const resolved of resolvedFields) {
      if (!resolved.control) continue;
      fieldsByControl.set(resolved.control, [...(fieldsByControl.get(resolved.control) ?? []), resolved]);
    }
    const duplicateTargets = new Set();
    for (const group of fieldsByControl.values()) {
      if (group.length > 1) group.forEach((resolved) => duplicateTargets.add(resolved.index));
    }

    return resolvedFields.map((resolved) => {
      const { field, index, control } = resolved;
      if (resolved.status) return { ...field, status: resolved.status, message: resolved.message };
      if (duplicateTargets.has(index)) {
        return { ...field, status: 'unsupported', message: '서로 다른 이력서 값이 같은 입력란에 연결되어 있습니다. 필드 별칭을 정리하세요.' };
      }
      const validationMessage = validateValue(control, String(field.proposedValue));
      if (validationMessage) return { ...field, status: 'validation-error', message: validationMessage };
      if (mode === 'inspect') return { ...field, status: 'ready' };
      const written = setControlValue(control, String(field.proposedValue));
      return written
        ? { ...field, status: 'ready', message: '페이지 입력란에 값을 넣었습니다.' }
        : { ...field, status: 'unsupported', message: '값을 입력하지 못했습니다.' };
    });
  }

  function run(request, adapter) {
    if (!adapter || adapter.policy === 'permission-required') {
      return { status: 'policy-blocked', fieldResults: [], message: '이 사이트는 사전 허가가 확인되기 전까지 페이지 자동화를 차단합니다.' };
    }
    if (!adapter.matchesPage(location.href, document)) {
      return { status: 'manual-step', fieldResults: [], message: '편집 화면이 아닙니다. 로그인 후 본인 이력서 편집 화면을 열어 다시 확인하세요.' };
    }
    const editorRoot = adapter.findEditorRoot?.(document);
    if (!(editorRoot instanceof Element) || !document.contains(editorRoot)) {
      return { status: 'manual-step', fieldResults: [], message: '본인 이력서 편집 폼의 경계를 확인하지 못했습니다. 값을 입력하지 않았습니다.' };
    }
    const controls = visibleControls(editorRoot);
    if (!controls.length) {
      return { status: 'manual-step', fieldResults: [], message: '편집 입력란을 찾지 못했습니다. 페이지 로딩, 로그인, 추가 인증 상태를 확인하세요.' };
    }

    const fields = flattenFields(request.sections);
    if (!fields.length) return { status: 'unsupported', fieldResults: [], message: '선택한 섹션에 입력할 값이 없습니다.' };
    const fieldResults = createResults(fields, request.mode, editorRoot);
    const ready = fieldResults.filter((field) => field.status === 'ready').length;
    const invalid = fieldResults.filter((field) => field.status === 'validation-error').length;
    const status = request.mode === 'apply' && ready > 0
      ? 'manual-step'
      : ready > 0
        ? 'ready'
        : invalid > 0
          ? 'validation-error'
          : 'unsupported';
    const message = request.mode === 'inspect'
      ? `편집 입력란 ${controls.length}개를 확인했습니다. 제안 값 ${ready}개가 대상 레이블과 일치합니다.`
      : ready > 0
        ? `${ready}개 필드에 값을 입력했습니다. 이력서 내용을 검토하고 사이트의 저장 버튼을 직접 눌러 완료하세요.`
        : '일치하는 입력란이 없어 아무 값도 변경하지 않았습니다.';
    return { status, fieldResults, message };
  }

  globalThis.AutoResumeCommon = { run, hasVisibleLabeledControl, findResumeEditorRoot, editorFingerprint };
})();
