const headers = {
  "content-type": "application/json; charset=utf-8",
  "cache-control": "no-store",
  "x-content-type-options": "nosniff"
};

function json(body, status = 200) {
  return new Response(JSON.stringify(body), { status, headers });
}

const reasons = new Set(["privacy", "spam", "harassment", "other"]);

export async function onRequestPost({ request, env }) {
  if (!env.DB) return json({ error: "질문 저장소가 연결되지 않았습니다." }, 503);
  if (!request.headers.get("content-type")?.includes("application/json")) {
    return json({ error: "JSON 형식으로 신고를 보내 주세요." }, 415);
  }

  let input;
  try { input = await request.json(); }
  catch { return json({ error: "신고 내용을 읽을 수 없습니다." }, 400); }
  if (!input || typeof input !== "object" || Array.isArray(input)) {
    return json({ error: "신고 형식이 올바르지 않습니다." }, 400);
  }

  const questionId = typeof input.questionId === "string" ? input.questionId : "";
  const reason = typeof input.reason === "string" ? input.reason : "";
  if (!questionId || questionId.length > 64 || !reasons.has(reason)) {
    return json({ error: "신고 항목을 확인해 주세요." }, 400);
  }

  try {
    const recent = await env.DB.prepare(
      `SELECT COUNT(*) AS total FROM question_reports
       WHERE question_id = ? AND created_at >= strftime('%Y-%m-%dT%H:%M:%fZ', 'now', '-1 day')`
    ).bind(questionId).all();
    if (Number(recent.results?.[0]?.total ?? 0) >= 10) {
      return json({ error: "이 게시글은 오늘 신고 가능한 수에 도달했습니다." }, 429);
    }

    const result = await env.DB.prepare(
      `INSERT INTO question_reports (id, question_id, reason)
       SELECT ?, id, ? FROM questions WHERE id = ? AND status = 'published'`
    ).bind(crypto.randomUUID(), reason, questionId).run();
    if (!result.meta?.changes) return json({ error: "게시글을 찾을 수 없습니다." }, 404);
    return json({ received: true }, 201);
  } catch {
    return json({ error: "신고를 저장하지 못했습니다. 잠시 후 다시 시도해 주세요." }, 503);
  }
}
