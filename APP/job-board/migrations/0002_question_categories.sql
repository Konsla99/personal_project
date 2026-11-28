ALTER TABLE questions
  ADD COLUMN category TEXT NOT NULL DEFAULT 'company'
  CHECK (category IN ('company', 'community', 'tip', 'resource'));

CREATE INDEX IF NOT EXISTS idx_questions_category_status_created
  ON questions(category, status, created_at DESC);
