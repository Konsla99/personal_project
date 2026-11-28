const config = window.CAREER_MAP_CONFIG ?? { dataUrl: "./data/jobs.json" };
const root = document.querySelector("#guide-detail");

function node(tag, text, className) {
  const element = document.createElement(tag);
  if (text != null) element.textContent = text;
  if (className) element.className = className;
  return element;
}

function localGuideLink(guide) {
  const link = node("a", guide.title, "guide-related-link");
  link.href = `./guide.html?id=${encodeURIComponent(guide.id)}`;
  return link;
}

function externalSource(source) {
  try {
    const url = new URL(source.url);
    if (!["https:", "http:"].includes(url.protocol)) return null;
    const link = node("a", source.title);
    link.href = url.href; link.target = "_blank"; link.rel = "noopener noreferrer";
    return link;
  } catch { return null; }
}

function localFigure(figure, className) {
  if (!figure || !/^\.\/assets\/[a-z0-9/-]+\.(?:png|jpg|webp|svg)$/.test(figure.src ?? "") || !figure.alt) return null;
  const element = node("figure", null, className);
  const image = node("img");
  image.src = figure.src;
  image.alt = figure.alt;
  image.loading = "lazy";
  image.decoding = "async";
  element.append(image);
  if (figure.caption) element.append(node("figcaption", figure.caption));
  return element;
}

function renderDiagram(diagram) {
  if (!Array.isArray(diagram?.steps) || diagram.steps.length < 2 || diagram.steps.length > 6) return null;
  const figure = node("figure", null, "guide-process-figure");
  if (diagram.title) figure.append(node("p", diagram.title, "guide-process-title"));
  const steps = node("ol", null, "guide-process-steps");
  for (const step of diagram.steps) {
    const item = node("li", null, "guide-process-step");
    item.append(node("strong", step.label));
    if (step.detail) item.append(node("span", step.detail));
    steps.append(item);
  }
  figure.append(steps);
  if (diagram.caption) figure.append(node("figcaption", diagram.caption, "guide-process-caption"));
  return figure;
}

function renderGuide(guide, article, guides) {
  document.title = `${guide.title} | 취업 준비 자료 | 커리어맵`;
  const wrap = node("article", null, "guide-article");
  const back = node("a", "← 취업 준비 자료로", "guide-back"); back.href = "./resources.html"; wrap.append(back);
  const header = node("header", null, "guide-article-header");
  header.append(node("p", [guide.industry, guide.category].filter(Boolean).join(" · "), "guide-article-category"), node("h1", guide.title), node("p", guide.description, "guide-article-lead"));
  if (article.updatedAt) header.append(node("p", `정리 ${article.updatedAt}`, "guide-article-date"));
  wrap.append(header);
  if (article.intro) wrap.append(node("p", article.intro, "guide-article-intro"));
  const heroFigure = localFigure(article.figure, "guide-hero-figure");
  if (heroFigure) wrap.append(heroFigure);
  for (const section of article.sections ?? []) {
    const block = node("section", null, "guide-article-section");
    block.append(node("h2", section.heading));
    for (const paragraph of section.paragraphs ?? []) block.append(node("p", paragraph));
    if (section.items?.length) {
      const list = node(section.ordered ? "ol" : "ul");
      for (const item of section.items) list.append(node("li", item));
      block.append(list);
    }
    const diagram = renderDiagram(section.diagram);
    if (diagram) block.append(diagram);
    for (const question of section.questions ?? []) {
      const card = node("div", null, "guide-question");
      card.append(node("h3", question.question), node("p", question.answer));
      if (question.followup) card.append(node("p", `더 생각해 보기: ${question.followup}`, "guide-followup"));
      block.append(card);
    }
    wrap.append(block);
  }
  const sources = (article.sources ?? []).map(externalSource).filter(Boolean);
  if (sources.length) {
    const section = node("section", null, "guide-article-sources");
    section.append(node("h2", "참고 자료"));
    const list = node("ul"); for (const link of sources) { const item = node("li"); item.append(link); list.append(item); } section.append(list); wrap.append(section);
  }
  const related = (article.related ?? []).map(id => guides.find(item => item.id === id)).filter(Boolean);
  if (related.length) {
    const section = node("section", null, "guide-related"); section.append(node("h2", "이어서 읽기"));
    const links = node("div", null, "guide-related-list"); related.forEach(item => links.append(localGuideLink(item))); section.append(links); wrap.append(section);
  }
  root.replaceChildren(wrap);
}

async function start() {
  try {
    const id = new URLSearchParams(location.search).get("id");
    if (!id) throw new Error("선택한 자료가 없습니다.");
    const response = await fetch(config.dataUrl, { cache: "no-store" });
    if (!response.ok) throw new Error("자료 목록을 불러오지 못했습니다.");
    const data = await response.json();
    const guides = Array.isArray(data.guides) ? data.guides : [];
    const guide = guides.find(item => item.id === id);
    if (!guide) throw new Error("요청하신 자료를 찾을 수 없습니다.");
    if (!/^\.\/data\/guides\/[a-z0-9-]+\.json$/.test(guide.contentFile ?? "")) throw new Error("자료 본문 주소를 확인할 수 없습니다.");
    const contentResponse = await fetch(guide.contentFile, { cache: "no-store" });
    if (!contentResponse.ok) throw new Error("자료 본문을 불러오지 못했습니다.");
    const content = await contentResponse.json();
    const article = content.articles?.[id];
    if (!article) throw new Error("요청하신 자료 본문을 찾을 수 없습니다.");
    renderGuide(guide, article, guides);
  } catch (error) {
    const notice = node("div", null, "guide-error");
    notice.append(node("h1", "자료를 표시할 수 없습니다"), node("p", error.message || "잠시 후 다시 시도해 주세요."));
    const back = node("a", "취업 준비 자료로 돌아가기", "guide-back"); back.href = "./resources.html"; notice.append(back); root.replaceChildren(notice);
  }
}
start();
