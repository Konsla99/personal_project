const config = window.CAREER_MAP_CONFIG ?? { dataUrl: "./data/jobs.json", ads: { enabled: false } };
const $ = (selector) => document.querySelector(selector);
const state = { jobs: [], guides: [], guideCategories: [], guideIndustry: "전체", guideCategory: "전체", guideQuery: "", occupations: [], industries: [], taxonomy: "occupations", selectedCategory: "", filters: { query: "", industry: "", occupation: "", experience: "", employment: "" }, sort: "latest" };

function safeUrl(value) {
  try { const url = new URL(value, location.href); return ["http:", "https:"].includes(url.protocol) ? url.href : "#"; }
  catch { return "#"; }
}
function externalLink(label, href, className = "") {
  const link = document.createElement("a"); link.textContent = label; link.href = safeUrl(href); link.className = className;
  if (link.href !== "#" && new URL(link.href, location.href).origin !== location.origin) { link.target = "_blank"; link.rel = "noopener noreferrer"; }
  return link;
}
function optionValues(key) { return [...new Set(state.jobs.map(job => job[key]).filter(Boolean))].sort((a,b)=>a.localeCompare(b,"ko")); }
function populateIndustries() {
  const select = $("#industry");
  for (const value of (state.industries.length ? state.industries : optionValues("industry"))) { const option = document.createElement("option"); option.value = value; option.textContent = value; select.append(option); }
}
function renderCategoryChips() {
  const categories = state.taxonomy === "occupations" ? state.occupations : state.industries;
  const container = $("#category-chips");
  container.replaceChildren(...categories.map(value => {
    const button = document.createElement("button"); button.type = "button";
    button.className = `category-chip${state.selectedCategory === value ? " is-selected" : ""}`;
    button.textContent = value; button.setAttribute("aria-pressed", String(state.selectedCategory === value));
    button.addEventListener("click", () => {
      state.selectedCategory = state.selectedCategory === value ? "" : value;
      if (state.taxonomy === "occupations") state.filters.occupation = state.selectedCategory;
      else state.filters.industry = state.selectedCategory;
      $("#industry").value = state.filters.industry;
      renderCategoryChips(); render();
    });
    return button;
  }));
}
function matches(job) {
  const query = state.filters.query.toLocaleLowerCase("ko");
  const haystack = [job.title,job.company,job.parentCompany,job.industry,job.occupation,...(job.skills ?? [])].join(" ").toLocaleLowerCase("ko");
  return (!query || haystack.includes(query)) && (!state.filters.industry || job.industry === state.filters.industry) && (!state.filters.occupation || job.occupationCategory === state.filters.occupation || job.occupation === state.filters.occupation || job.occupation?.includes(state.filters.occupation)) && (!state.filters.experience || job.experience === state.filters.experience) && (!state.filters.employment || job.employment === state.filters.employment);
}
function formatDeadline(value) { if (!value) return "마감일 미정"; const date = new Date(`${value}T00:00:00`); return Number.isNaN(date.valueOf()) ? "마감일 확인 필요" : `~ ${new Intl.DateTimeFormat("ko-KR",{month:"short",day:"numeric"}).format(date)}`; }
function experienceLabel(job) { if (job.experience === "경력" && Number.isFinite(job.yearsMin)) return `${job.yearsMin < 1 ? `${Math.round(job.yearsMin * 12)}개월` : `${job.yearsMin}년`}+`; if (job.experience === "신입") return "신입"; return job.experience || "경력 미기재"; }
function renderJob(job) {
  const article = document.createElement("article"); article.className = "job-card";
  const visual = document.createElement("div"); visual.className = "job-visual";
  if (job.media?.url && job.media.rightsStatus === "authorized") {
    const image = document.createElement("img"); image.src = safeUrl(job.media.url); image.alt = job.media.alt || `${job.company} 채용 이미지`; image.loading = "lazy"; visual.append(image);
  } else {
    const symbol = document.createElement("span"); symbol.className = "job-visual-symbol"; symbol.textContent = job.company?.slice(0, 1) || "C";
    const caption = document.createElement("span"); caption.className = "job-visual-caption"; caption.textContent = job.industry || "채용 공고"; visual.append(symbol, caption);
  }
  const main = document.createElement("div"); main.className = "job-main";
  const meta = document.createElement("div"); meta.className = "job-meta";
  [job.industry, experienceLabel(job), job.employment].filter(Boolean).forEach((text,index)=>{ const tag=document.createElement("span");tag.className=index===1&&text==="신입"?"tag tag-new":"tag";tag.textContent=text;meta.append(tag); });
  const heading = document.createElement("h3"); heading.textContent = job.title;
  const company = document.createElement("p"); company.className = "job-company"; company.textContent = job.parentCompany ? `${job.company} · ${job.parentCompany}` : job.company;
  const summary = document.createElement("p"); summary.className="job-summary";summary.textContent=job.summary || "공고 원문에서 상세 조건을 확인해 주세요.";
  const skills=document.createElement("div");skills.className="skill-list";(job.skills??[]).slice(0,4).forEach(skill=>{const chip=document.createElement("span");chip.textContent=skill;skills.append(chip);});
  main.append(meta,heading,company,summary,skills);
  const side=document.createElement("div");side.className="job-side";
  const deadline=document.createElement("span");deadline.className="deadline";deadline.textContent=formatDeadline(job.deadline);
  const location=document.createElement("span");location.className="job-location";location.textContent=job.location||"근무지 미기재";
  const details = externalLink("공고 자세히 보기", `./job.html?id=${encodeURIComponent(job.id)}`, "detail-link");
  const source=externalLink("공고 원문 보기 ↗",job.sourceUrl,"source-link");
  const verified=document.createElement("span");verified.className="verified";verified.textContent=`확인 ${job.verifiedAt||"날짜 미기재"}`;
  side.append(deadline,location,details,source,verified);article.append(visual,main,side);
  if (job.resources?.length) { const related=document.createElement("div");related.className="related-resources";related.append(document.createTextNode("함께 읽기"));job.resources.slice(0,2).forEach(resource=>related.append(externalLink(`${resource.type?resource.type+" · ":""}${resource.title}`,resource.url)));article.append(related); }
  return article;
}
function render() {
  let jobs=state.jobs.filter(matches);
  jobs.sort((a,b)=>state.sort==="deadline"?(a.deadline||"9999").localeCompare(b.deadline||"9999"):(b.verifiedAt||"").localeCompare(a.verifiedAt||""));
  const list=$("#job-list");list.replaceChildren(...jobs.map(renderJob));$("#result-count").textContent=String(jobs.length);$("#empty-state").hidden=jobs.length>0;
  const active=Object.entries({검색어:state.filters.query,산업:state.filters.industry,직무:state.filters.occupation,경력:state.filters.experience,고용형태:state.filters.employment}).filter(([,value])=>value);
  $("#active-filters").replaceChildren(...active.map(([name,value])=>{const chip=document.createElement("span");chip.className="filter-chip";chip.textContent=`${name}: ${value}`;return chip;}));
}
function renderGuides() {
  const grid=$("#guide-list");
  const industries=[...new Set(state.guides.map(guide=>guide.industry).filter(Boolean))];
  const industryFilter=$("#guide-industries");
  const categories=[...new Set(state.guideCategories.length?state.guideCategories:state.guides.map(guide=>guide.category).filter(Boolean))];
  const makeFilter=(value, key, container)=>{
    const button=document.createElement("button");button.type="button";button.className=`guide-filter${state[key]===value?" is-selected":""}`;button.textContent=value;button.setAttribute("aria-pressed",String(state[key]===value));
    button.addEventListener("click",()=>{state[key]=value;renderGuides();[...container.querySelectorAll("button")].find(item=>item.textContent===value)?.focus({preventScroll:true});});return button;
  };
  industryFilter.replaceChildren(...["전체",...industries].map(value=>makeFilter(value,"guideIndustry",industryFilter)));
  const categoryFilter=$("#guide-categories");
  categoryFilter.replaceChildren(...["전체",...categories].map(value=>makeFilter(value,"guideCategory",categoryFilter)));
  $("#semiconductor-intro").hidden=state.guideIndustry!=="반도체·전자";
  const query=state.guideQuery.toLocaleLowerCase("ko");
  const guides=state.guides.filter(guide=>
    (state.guideIndustry==="전체"||guide.industry===state.guideIndustry)&&
    (state.guideCategory==="전체"||!state.guideCategory||guide.category===state.guideCategory)&&
    (!query||[guide.title,guide.description,guide.category,guide.industry,...(guide.keywords||[])].filter(Boolean).join(" ").toLocaleLowerCase("ko").includes(query))
  );
  $("#guide-result-count").textContent=String(guides.length);
  $("#guide-empty-state").hidden=guides.length>0;
  grid.replaceChildren(...guides.map(guide=>{
    const card=document.createElement("article");card.className="guide-card";const top=document.createElement("div");top.className="guide-card-top";const category=document.createElement("span");category.className="guide-category";category.textContent=[guide.industry,guide.category].filter(Boolean).join(" · ");top.append(category);
    const title=document.createElement("h3");title.textContent=guide.title||"제목 미기재";const desc=document.createElement("p");desc.textContent=guide.description||"원문에서 자료 내용을 확인해 주세요.";
    const link=externalLink("자료 읽기",`./guide.html?id=${encodeURIComponent(guide.id)}`,"guide-link");card.append(top,title,desc,link);return card;
  }));
}
function setupJobFilters() {
  if (!$("#job-list")) return;
  $("#search").addEventListener("input",e=>{state.filters.query=e.target.value.trim();render();});
  for(const [id,key] of [["industry","industry"],["experience","experience"],["employment","employment"]])$("#"+id).addEventListener("change",e=>{state.filters[key]=e.target.value;if(key==="industry"&&state.taxonomy==="industries"){state.selectedCategory=e.target.value;renderCategoryChips();}render();});
  $("#sort").addEventListener("change",e=>{state.sort=e.target.value;render();});
  $("#reset-filters").addEventListener("click",()=>{$("#search").value="";for(const id of ["industry","experience","employment"])$("#"+id).value="";state.filters={query:"",industry:"",occupation:"",experience:"",employment:""};state.selectedCategory="";renderCategoryChips();render();});
  document.querySelectorAll(".category-tab").forEach(tab=>tab.addEventListener("click",()=>{
    const nextTaxonomy=tab.dataset.taxonomy;
    if(nextTaxonomy!==state.taxonomy){if(nextTaxonomy==="occupations")state.filters.industry="";else state.filters.occupation="";}
    state.taxonomy=nextTaxonomy;
    document.querySelectorAll(".category-tab").forEach(item=>{const active=item===tab;item.classList.toggle("is-active",active);item.setAttribute("aria-selected",String(active));});
    state.selectedCategory=state.taxonomy==="occupations"?state.filters.occupation:state.filters.industry;
    $("#industry").value=state.filters.industry;
    renderCategoryChips();render();
  }));
}
function setupGuideFilters() {
  if (!$("#guide-list")) return;
  $("#guide-search").addEventListener("input",e=>{state.guideQuery=e.target.value.trim();renderGuides();});
  $("#reset-guide-filters").addEventListener("click",()=>{$("#guide-search").value="";state.guideIndustry="전체";state.guideCategory="전체";state.guideQuery="";renderGuides();$("#guide-search").focus();});
}
async function start() {
  const hasJobs = Boolean($("#job-list"));
  const hasGuides = Boolean($("#guide-list"));
  if (!hasJobs && !hasGuides) return;
  setupJobFilters();
  setupGuideFilters();
  const heading = $(hasJobs ? "#jobs .section-heading" : "#guides .section-heading");
  try { const response=await fetch(config.dataUrl,{cache:"no-store"});if(!response.ok)throw new Error(`공고 자료를 불러오지 못했습니다 (${response.status})`);const data=await response.json();state.jobs=Array.isArray(data.jobs)?data.jobs:[];state.guides=Array.isArray(data.guides)?data.guides:[];state.guideCategories=Array.isArray(data.guideCategories)?data.guideCategories:[];
    state.occupations=data.occupations||[];state.industries=data.industries||[];
    if(data.notice && hasJobs){const note=document.createElement("p");note.className="sample-notice";note.textContent=data.notice;heading.after(note);}
  } catch(error) { const note=document.createElement("p");note.className="load-error";note.textContent="자료를 불러오지 못했습니다. 잠시 후 다시 확인해 주세요.";heading.after(note);console.error(error); }
  if (hasJobs) { populateIndustries();renderCategoryChips();render(); }
  if (hasGuides) renderGuides();
}
start();
