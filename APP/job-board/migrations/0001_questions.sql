PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS questions (
  id TEXT PRIMARY KEY NOT NULL,
  company TEXT NOT NULL CHECK (length(company) BETWEEN 1 AND 80),
  title TEXT NOT NULL CHECK (length(title) BETWEEN 1 AND 100),
  body TEXT NOT NULL CHECK (length(body) BETWEEN 1 AND 1200),
  alias TEXT NOT NULL CHECK (length(alias) BETWEEN 1 AND 24),
  status TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'published', 'hidden')),
  created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
);

CREATE INDEX IF NOT EXISTS idx_questions_company_status_created
  ON questions(company, status, created_at DESC);

CREATE INDEX IF NOT EXISTS idx_questions_status_created
  ON questions(status, created_at DESC);

CREATE TABLE IF NOT EXISTS question_reports (
  id TEXT PRIMARY KEY NOT NULL,
  question_id TEXT NOT NULL REFERENCES questions(id) ON DELETE CASCADE,
  reason TEXT NOT NULL CHECK (reason IN ('privacy', 'spam', 'harassment', 'other')),
  created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
);

CREATE INDEX IF NOT EXISTS idx_question_reports_question_created
  ON question_reports(question_id, created_at DESC);
