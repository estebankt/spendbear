-- Runs events again that the app gave up on. Fix the cause first: see last_error.
-- It is safe to repeat an event: totals are recalculated, and alerts and imports are not duplicated.
--
-- Look at them:
--   SELECT id, event_type, failed_at, last_error FROM shared.outbox_messages
--   WHERE failed_at IS NOT NULL AND processed_at IS NULL;
--
-- Run them again:
--   psql "$DATABASE_URL" -f scripts/replay-failed-events.sql

UPDATE shared.outbox_messages
SET failed_at = NULL, next_attempt_at = NULL, retry_count = 0
WHERE failed_at IS NOT NULL AND processed_at IS NULL;
