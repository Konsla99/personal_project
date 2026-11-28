const headers = {
  "content-type": "application/json; charset=utf-8",
  "cache-control": "no-store",
  "x-content-type-options": "nosniff"
};

const publicCategories = new Set(["community", "tip", "resource"]);
const categoryLabels = {
  community: "취업 준비 커뮤니티",
  tip: "취업 TIP",
  resource: "자료·공고 질문"
};

function json(body, status = 200) {
  return new Response(JSON.stringify(body), { status, headers });
}

function hasContactInfo(value) {
  return /[\w.%+-]+@[\w.-]+\.[A-Za-z]{2,}/.test(value)
    || /\b01[016789][ -]?\d{3,4}[ -]?\d{4}\b/.test(value)
    || /\b\d{6}-?[1-4]\d{6}\b/.test(value);
}

export async function onRequestGet({ request, env }) {
  if (!env.DB) return json({ error: "게시판 저장소가 연결되지 않았습니다." }, 503);

  const url = new URL(request.url);
  const company = url.searchParams.get("company")?.trim() ?? "";
  const category = url.searchParams.get("category")?.trim() ?? "";
  if (company) {
    if (company.length > 80) return json({ error: "회사 정보가 올바르지 않습니다." }, 400);
    try {
      const result = await env.DB.prepare(
        `SELECT id, company, category, title, body, alias, created_at AS createdAt
         FROM questions
         WHERE company = ? AND category = 'company' AND status = 'published'
         ORDER BY created_at DESC
         LIMIT 100`
      ).bind(company).all();
      return json({ questions: result.results ?? [] });
    } catch {
      return json({ error: "회사 질문 목록을 불러오지 못했습니다." }, 503);
    }
  }
  if (!publicCategories.has(category)) return json({ error: "게시판 분류가 올바르지 않습니다." }, 400);

  try {
    const result = await env.DB.prepare(
      `SELECT id, company, category, title, body, alias, created_at AS createdAt
       FROM questions
       WHERE category = ? AND status = 'published'
       ORDER BY created_at DESC
       LIMIT 100`
    ).bind(category).all();
    return json({ questions: result.results ?? [] });
  } catch {
    return json({ error: "게시글 목록을 불러오지 못했습니다." }, 503);
  }
}

export async function onRequestPost({ request, env }) {
  if (!env.DB) return json({ error: "게시판 저장소가 연결되지 않았습니다." }, 503);
  if (!request.headers.get("content-type")?.includes("application/json")) {
    return json({ error: "JSON 형식으로 게시글을 보내 주세요." }, 415);
  }
  const contentLength = Number(request.headers.get("content-length") || 0);
  if (contentLength > 8192) return json({ error: "게시글 내용이 너무 깁니다." }, 413);

  let input;
  try { input = await request.json(); }
  catch { return json({ error: "게시글 내용을 읽을 수 없습니다." }, 400); }
  if (!input || typeof input !== "object" || Array.isArray(input)) {
    return json({ error: "게시글 형식이 올바르지 않습니다." }, 400);
  }

  const category = typeof input.category === "string" ? input.category.trim() : "company";
  if (category !== "company" && !publicCategories.has(category)) {
    return json({ error: "게시판 분류가 올바르지 않습니다." }, 400);
  }
  const requestedCompany = typeof input.company === "string" ? input.company.trim() : "";
  const company = category === "company" ? requestedCompany : categoryLabels[category];
  const title = typeof input.title === "string" ? input.title.trim() : "";
  const body = typeof input.body === "string" ? input.body.trim() : "";
  const alias = typeof input.alias === "string" && input.alias.trim() ? input.alias.trim() : "익명";
  const website = typeof input.website === "string" ? input.website.trim() : "";

  if (website) return json({ error: "게시글을 등록할 수 없습니다." }, 400);
  if (!company || company.length > 80 || !title || title.length > 100 || !body || body.length > 1200 || alias.length > 24) {
    return json({ error: "게시판, 제목, 내용 또는 닉네임 길이를 확인해 주세요." }, 400);
  }
  if (hasContactInfo(`${alias}\n${title}\n${body}`)) {
    return json({ error: "개인 연락처는 게시할 수 없습니다. 연락처를 지우고 다시 등록해 주세요." }, 400);
  }

  try {
    const pending = category === "company"
      ? await env.DB.prepare(
        `SELECT COUNT(*) AS total FROM questions
         WHERE category = ? AND company = ? AND status = 'pending'
         AND created_at >= strftime('%Y-%m-%d', 'now')`
      ).bind(category, company).all()
      : await env.DB.prepare(
        `SELECT COUNT(*) AS total FROM questions
         WHERE category = ? AND status = 'pending'
         AND created_at >= strftime('%Y-%m-%d', 'now')`
      ).bind(category).all();
    if (Number(pending.results?.[0]?.total ?? 0) >= 20) {
      return json({ error: "이 게시판은 오늘 등록 가능한 수에 도달했습니다. 운영자 확인을 기다려 주세요." }, 429);
    }
    const dailyPending = await env.DB.prepare(
      `SELECT COUNT(*) AS total FROM questions
       WHERE status = 'pending' AND created_at >= strftime('%Y-%m-%d', 'now')`
    ).all();
    if (Number(dailyPending.results?.[0]?.total ?? 0) >= 100) {
      return json({ error: "오늘 전체 게시글 접수 한도에 도달했습니다. 운영자 확인을 기다려 주세요." }, 429);
    }

    const id = crypto.randomUUID();
    await env.DB.prepare(
      `INSERT INTO questions (id, company, category, title, body, alias, status)
       VALUES (?, ?, ?, ?, ?, ?, 'pending')`
    ).bind(id, company, category, title, body, alias).run();
    return json({ id, status: "pending", category }, 201);
  } catch {
    return json({ error: "게시글을 저장하지 못했습니다. 데이터베이스 마이그레이션을 확인해 주세요." }, 503);
  }
}
