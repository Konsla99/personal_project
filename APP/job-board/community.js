const config = window.CAREER_MAP_CONFIG ?? {};
const root = document.querySelector("#community");
const params = new URLSearchParams(location.search);
const requestedCompany = params.get("company")?.trim().slice(0, 80) || "";
const companyMode = Boolean(requestedCompany);
const boards = {
  general: { category: "community", title: "취업 준비 커뮤니티", label: "자유 이야기", description: "취업 준비 과정에서 나누고 싶은 이야기와 질문을 공유하세요.", formTitle: "이야기 남기기", submitLabel: "게시글 등록" },
  tip: { category: "tip", title: "취업 TIP", label: "취업 TIP", description: "준비하면서 얻은 방법과 작은 팁을 나눠 보세요.", formTitle: "TIP 공유하기", submitLabel: "TIP 등록" },
  resource: { category: "resource", title: "자료·공고 질문", label: "자료·공고 질문", description: "준비 자료와 채용 공고를 보며 생긴 질문을 나눠 보세요.", formTitle: "질문 남기기", submitLabel: "질문 등록" }
};
const requestedBoard = params.get("board");
const boardKey = requestedBoard && Object.prototype.hasOwnProperty.call(boards, requestedBoard) ? requestedBoard : "general";
const board = boards[boardKey];
const category = companyMode ? "company" : board.category;
const apiRoot = (config.communityApi?.base || "/api").replace(/\/$/, "");
const storageKey = `career-map:questions:${companyMode ? `company:${requestedCompany}` : `category:${category}`}`;
const state = { mode: "local", questions: [], error: "" };

const el = (tag, text, className) => {
  const node = document.createElement(tag);
  if (text != null) node.textContent = text;
  if (className) node.className = className;
  return node;
};

function loadLocal() {
  try {
    const value = JSON.parse(localStorage.getItem(storageKey) || "[]");
    return Array.isArray(value) ? value : [];
  } catch {
    return [];
  }
}

function noticeText() {
  if (state.mode === "server") return "게시글은 운영자 확인 후 공개됩니다. 실명, 학교, 연락처, 이메일, 주소, 지원서 원문 등 개인정보를 올리지 마세요.";
  if (state.mode === "unavailable") return "공용 게시판에 연결할 수 없습니다. 게시글은 저장되지 않습니다. 잠시 후 다시 확인해 주세요.";
  return "현재는 로컬 시연으로 동작합니다. 게시글은 이 브라우저에만 저장되며 다른 방문자와 공유되지 않습니다.";
}

function formatDate(value) {
  const date = new Date(value);
  return Number.isNaN(date.valueOf()) ? "날짜 미기재" : new Intl.DateTimeFormat("ko-KR", { dateStyle: "medium" }).format(date);
}

function reportForm(questionId) {
  const details = el("details", null, "question-report");
  details.append(el("summary", "게시글 신고"));
  const form = el("form", null, "report-form");
  const label = el("label", "신고 사유");
  const select = document.createElement("select");
  select.name = "reason";
  [["privacy", "개인정보 노출"], ["spam", "광고·스팸"], ["harassment", "비방·부적절한 내용"], ["other", "기타" ]].forEach(([value, text]) => {
    const option = el("option", text);
    option.value = value;
    select.append(option);
  });
  label.append(select);
  const submit = el("button", "신고 보내기");
  submit.type = "submit";
  const message = el("p", null, "form-message");
  form.append(label, submit, message);
  form.addEventListener("submit", event => sendReport(event, questionId, select.value, submit, message));
  details.append(form);
  return details;
}

function renderList(list) {
  list.replaceChildren();
  const count = root.querySelector(".question-board-heading span");
  if (count) count.textContent = `${state.questions.length}개`;
  if (state.mode === "unavailable") {
    list.append(el("p", state.error || "서버에서 게시판을 불러오지 못했습니다.", "empty-inline"));
    return;
  }
  if (!state.questions.length) {
    const itemName = companyMode ? "질문" : "게시글";
    list.append(el("p", state.mode === "server" ? `공개된 ${itemName}이 없습니다. 글을 남기면 운영자 확인 후 게시됩니다.` : `아직 등록된 ${itemName}이 없습니다. 첫 글을 남겨보세요.`, "empty-inline"));
    return;
  }

  state.questions.forEach(post => {
    const card = el("article", null, "question-card");
    card.append(el("h3", post.title), el("p", post.body), el("div", `${post.alias || "익명"} · ${formatDate(post.createdAt || post.created_at)}`, "question-meta"));
    if (state.mode === "server") card.append(reportForm(post.id));
    list.append(card);
  });
}

async function sendReport(event, questionId, reason, submit, message) {
  event.preventDefault();
  submit.disabled = true;
  message.textContent = "신고를 보내는 중입니다.";
  try {
    const response = await fetch(`${apiRoot}/question-reports`, {
      method: "POST",
      headers: { "content-type": "application/json", accept: "application/json" },
      body: JSON.stringify({ questionId, reason })
    });
    if (!response.ok) throw new Error("신고를 접수하지 못했습니다.");
    message.textContent = "신고를 접수했습니다. 운영자가 확인합니다.";
  } catch (error) {
    message.textContent = error.message || "신고를 보내지 못했습니다. 잠시 후 다시 시도해 주세요.";
    submit.disabled = false;
  }
}

async function refreshQuestions() {
  try {
    const scope = companyMode ? `company=${encodeURIComponent(requestedCompany)}` : `category=${encodeURIComponent(category)}`;
    const response = await fetch(`${apiRoot}/questions?${scope}`, {
      headers: { accept: "application/json" },
      cache: "no-store"
    });
    const contentType = response.headers.get("content-type") || "";
    if (response.status === 404 || !contentType.includes("application/json")) {
      state.mode = "local";
      state.questions = loadLocal();
      return;
    }
    const data = await response.json();
    if (!response.ok) {
      state.mode = "unavailable";
      state.error = data.error || "서버에서 게시판을 불러오지 못했습니다.";
      state.questions = [];
      return;
    }
    state.mode = "server";
    state.questions = Array.isArray(data.questions) ? data.questions : [];
  } catch {
    state.mode = "local";
    state.questions = loadLocal();
  }
}

async function submitQuestion(event, form, fields, list, submit, message) {
  event.preventDefault();
  const title = fields.title.value.trim();
  const body = fields.body.value.trim();
  const alias = fields.alias.value.trim() || "익명";
  if (!title || !body || title.length > 100 || body.length > 1200 || alias.length > 24) {
    message.textContent = "제목, 내용, 닉네임 길이를 확인해 주세요.";
    return;
  }
  if (/[\w.%+-]+@[\w.-]+\.[A-Za-z]{2,}|\b01[016789][ -]?\d{3,4}[ -]?\d{4}\b/.test(`${alias}\n${title}\n${body}`)) {
      message.textContent = "개인 이메일과 전화번호는 게시할 수 없습니다. 내용을 고쳐 주세요.";
    return;
  }
  submit.disabled = true;
  message.textContent = state.mode === "server" ? "게시글을 등록하는 중입니다." : "게시글을 저장하는 중입니다.";

  if (state.mode === "server") {
    try {
      const response = await fetch(`${apiRoot}/questions`, {
        method: "POST",
        headers: { "content-type": "application/json", accept: "application/json" },
        body: JSON.stringify({ ...(companyMode ? { company: requestedCompany } : {}), category, title, body, alias, website: fields.website.value })
      });
      const result = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(result.error || "게시글을 등록하지 못했습니다.");
      form.reset();
      message.textContent = "게시글이 등록됐습니다. 운영자 확인 후 공개됩니다.";
      await refreshQuestions();
      renderList(list);
    } catch (error) {
      message.textContent = error.message || "게시글을 등록하지 못했습니다. 잠시 후 다시 시도해 주세요.";
    }
  } else if (state.mode === "local") {
    const posts = loadLocal();
    posts.unshift({ id: crypto.randomUUID(), category, title, body, alias, createdAt: new Date().toISOString() });
    try {
      localStorage.setItem(storageKey, JSON.stringify(posts));
      state.questions = posts;
      form.reset();
      message.textContent = "이 브라우저에 저장했습니다. 다른 방문자와 공유되지는 않습니다.";
      renderList(list);
    } catch {
      message.textContent = "브라우저 저장 공간에 기록하지 못했습니다.";
    }
  } else {
    message.textContent = "공용 게시판에 연결할 수 없어 게시글을 저장하지 않았습니다.";
  }

  submit.disabled = state.mode === "unavailable";
}

function render() {
  const pageTitle = companyMode ? `${requestedCompany} 질문 공간` : board.title;
  document.title = `${pageTitle} | 커리어맵`;
  const wrap = el("div", null, "community-wrap");
  const back = el("a", companyMode ? "← 채용 공고 보기" : "← 서비스 홈", "back-link");
  back.href = companyMode ? "./jobs.html" : "./index.html";
  wrap.append(back);

  const boardNav = el("nav", null, "community-board-nav");
  boardNav.setAttribute("aria-label", "커뮤니티 분류");
  for (const [key, item] of Object.entries(boards)) {
    const link = el("a", item.label);
    link.href = `./community.html?board=${key}`;
    if (!companyMode && key === boardKey) link.setAttribute("aria-current", "page");
    boardNav.append(link);
  }
  if (companyMode) {
    const jobsLink = el("a", "채용 공고", "community-jobs-link");
    jobsLink.href = "./jobs.html";
    boardNav.append(jobsLink);
  }
  wrap.append(boardNav);

  const hero = el("section", null, "community-header");
  hero.append(
    el("p", companyMode ? "COMPANY Q&A" : "CAREER COMMUNITY", "eyebrow"),
    el("h1", companyMode ? `${requestedCompany} 질문 공간` : pageTitle),
    el("p", companyMode ? "채용 과정과 직무에 관해 궁금한 점을 나눠 보세요." : board.description)
  );
  wrap.append(hero, el("aside", noticeText(), state.mode === "server" ? "server-community-notice" : "local-only-notice"));

  const form = el("form", null, "question-form");
  form.append(el("h2", companyMode ? "질문 남기기" : board.formTitle));
  const titleLabel = el("label", companyMode ? "질문 제목" : "게시글 제목");
  const title = document.createElement("input");
  title.name = "title"; title.maxLength = 100; title.required = true;
  title.placeholder = companyMode ? "예: 이 직무의 포트폴리오에서 어떤 부분을 강조하면 좋을까요?" : "제목을 입력해 주세요.";
  titleLabel.append(title);
  const bodyLabel = el("label", companyMode ? "질문 내용" : "게시글 내용");
  const body = document.createElement("textarea");
  body.name = "body"; body.rows = 4; body.maxLength = 1200; body.required = true;
  body.placeholder = "실명·학교·연락처·이메일·주소·지원서 원문 등 개인정보는 적지 마세요.";
  bodyLabel.append(body);
  const aliasLabel = el("label", "닉네임 (선택)");
  const alias = document.createElement("input");
  alias.name = "alias"; alias.maxLength = 24; alias.placeholder = "비워 두면 익명으로 표시됩니다.";
  aliasLabel.append(alias);
  const honeypotLabel = el("label", "웹사이트");
  honeypotLabel.className = "honeypot"; honeypotLabel.setAttribute("aria-hidden", "true");
  const website = document.createElement("input");
  website.name = "website"; website.tabIndex = -1; website.autocomplete = "off"; website.setAttribute("aria-hidden", "true");
  honeypotLabel.append(website);
  const submit = el("button", companyMode ? "질문 등록" : board.submitLabel);
  submit.type = "submit";
  submit.disabled = state.mode === "unavailable";
  const message = el("p", null, "form-message");
  form.append(titleLabel, bodyLabel, aliasLabel, honeypotLabel, submit, message);
  const fields = { title, body, alias, website };
  form.addEventListener("submit", event => submitQuestion(event, form, fields, list, submit, message));
  wrap.append(form);

  const board = el("section", null, "question-board");
  const heading = el("div", null, "question-board-heading");
  heading.append(el("h2", companyMode ? "이 회사의 질문" : "게시글"), el("span", `${state.questions.length}개`));
  const list = el("div", null, "question-list");
  board.append(heading, list);
  wrap.append(board);
  root.replaceChildren(wrap);
  renderList(list);
}

async function start() {
  await refreshQuestions();
  render();
}

start();
