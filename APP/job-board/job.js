const config = window.CAREER_MAP_CONFIG ?? { dataUrl: "./data/jobs.json" };
const root = document.querySelector("#job-detail");
const safeUrl = value => { try { const url = new URL(value, location.href); return ["http:","https:"].includes(url.protocol) ? url.href : "#"; } catch { return "#"; } };
const node = (tag, text, className) => { const el = document.createElement(tag); if (text != null) el.textContent = text; if (className) el.className = className; return el; };
const link = (label, href, className) => {
  const el = node("a", label, className);
  el.href = safeUrl(href);
  if (el.href !== "#" && new URL(el.href, location.href).origin !== location.origin) {
    el.target = "_blank";
    el.rel = "noopener noreferrer";
  }
  return el;
};
function section(title, values) {
  if (!Array.isArray(values) || values.length === 0) return null;
  const block=node("section",null,"detail-block");block.append(node("h2",title));
  const list=node("ul");values.forEach(value=>list.append(node("li",value)));block.append(list);return block;
}
function renderResource(resource) {
  const item=node("a",null,"resource-item");item.href=safeUrl(resource.url);item.target="_blank";item.rel="noopener noreferrer";
  const type=node("span",resource.type||"참고 자료","resource-type");item.append(type,node("strong",resource.title),node("span",resource.description||"자료 보기","resource-description"));return item;
}
function renderJob(job) {
  document.title=`${job.title} | ${job.company} | 커리어맵`;
  const wrap=node("div",null,"detail-wrap");
  wrap.append(link("← 공고 목록으로", "./jobs.html", "back-link"));
  if(job.status==="예시")wrap.append(node("p","화면 확인용 예시 공고입니다. 실제 채용 중인 공고가 아닙니다.","sample-notice"));
  if(job.contentRightsStatus==="pending")wrap.append(node("p","출처를 확인해 편집한 시연 자료입니다. 재게시·상업 이용 허용 범위를 확인 중입니다.","rights-note"));
  const head=node("section",null,"detail-header");
  const hero=node("div",null,"detail-media");
  if(job.media?.url && job.media.rightsStatus==="authorized") {const image=node("img");image.src=safeUrl(job.media.url);image.alt=job.media.alt||`${job.company} 제공 채용 이미지`;image.loading="eager";hero.append(image);}
  else {
    hero.classList.add("detail-media-fallback");
    hero.append(node("span",job.company?.slice(0,1)||"C","detail-monogram"),node("span",`${job.industry} · ${job.occupation}`,"detail-media-caption"));
    if(job.media?.url && job.media.rightsStatus!=="authorized") hero.append(link("출처 사이트에서 이미지 보기 ↗",job.media.sourceUrl||job.sourceUrl,"media-source-link"));
  }
  const summary=node("div",null,"detail-intro");
  const tags=node("div",null,"job-meta");[job.industry,job.occupationCategory||job.occupation,job.experience,job.employment].filter(Boolean).forEach(tag=>tags.append(node("span",tag,"tag")));
  summary.append(tags,node("h1",job.title),node("p",job.company,"detail-company"),node("p",job.editorialSummary||job.summary,"detail-summary"));
  const actions=node("div",null,"detail-actions");actions.append(link("지원하러 가기 ↗",job.applyUrl||job.sourceUrl,"apply-button"),link(`${job.company} 채용 원문`,job.sourceUrl,"official-link"));
  summary.append(actions);head.append(hero,summary);wrap.append(head);
  if(job.media?.url && job.media.rightsStatus!=="authorized") wrap.append(node("p","공고 이미지는 출처의 이용 허용을 확인한 후 표시합니다.","rights-note"));
  const facts=node("div",null,"detail-facts");[["근무지",job.location||"원문 확인"],["모집 마감",job.deadline||"마감일 미정 · 원문 확인"],["경력",job.experience||"미기재"],["급여",job.salary||"원문 확인"],["마지막 확인",job.verifiedAt||"확인일 미기재"]].forEach(([label,value])=>{const item=node("div",null,"fact");item.append(node("span",label),node("strong",value));facts.append(item);});wrap.append(facts);
  const columns=node("div",null,"detail-columns");const primary=node("div",null,"detail-primary");
  primary.append(node("p","POSITION BRIEF","eyebrow"),node("h2","이런 일을 하게 돼요"),node("p",job.editorialSummary||job.summary,"detail-copy"));
  for(const [title,key] of [["주요 업무","responsibilities"],["지원 자격","qualifications"],["우대 사항","preferred"],["채용 절차","process"],["제출 서류","applicationDocuments"],["복지·근무 환경","benefits"]]){const block=section(title,job[key]);if(block)primary.append(block);}
  const sidebar=node("aside",null,"detail-sidebar");sidebar.append(node("p","RELATED MATERIALS","eyebrow"),node("h2","관련 자료 살피기"));
  if(job.resources?.length){const resources=node("div",null,"resource-list");job.resources.forEach(r=>resources.append(renderResource(r)));sidebar.append(resources);}else sidebar.append(node("p","연결된 자료가 아직 없습니다.","empty-inline"));
  sidebar.append(node("p",`원문: ${job.sourceName||"출처 미기재"}`,"source-credit"),link("공고 원문에서 다시 확인 ↗",job.sourceUrl,"official-link"));
  columns.append(primary,sidebar);wrap.append(columns);
  const community=node("section",null,"company-community-cta");community.append(node("div",null,"community-icon"));const copy=node("div");copy.append(node("p","CAREER COMMUNITY","eyebrow"),node("h2",`${job.company}에 대해 질문해 보세요`),node("p","채용 과정과 직무에 관한 질문을 회사별 대화 공간에서 살펴봅니다."));community.append(copy,link("해당 회사 질문하러 가기",`./community.html?company=${encodeURIComponent(job.company)}`,"community-button"));wrap.append(community);
  root.replaceChildren(wrap);
}
async function start(){
  const id=new URLSearchParams(location.search).get("id");
  try{const response=await fetch(config.dataUrl,{cache:"no-store"});if(!response.ok)throw new Error("데이터를 불러오지 못했습니다.");const data=await response.json();const job=data.jobs?.find(item=>item.id===id);if(!job)throw new Error("공고를 찾을 수 없습니다.");renderJob(job);}
  catch(error){root.replaceChildren(node("div",null,"empty-detail"),);const box=root.firstElementChild;box.append(node("h1","공고 정보를 열 수 없습니다."),node("p",error.message),link("목록으로 돌아가기","./jobs.html","apply-button"));}
}
start();
