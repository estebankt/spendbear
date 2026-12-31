CREATE SCHEMA IF NOT EXISTS shared;

CREATE TABLE IF NOT EXISTS shared.outbox_messages (
    id              UUID PRIMARY KEY,
    event_type      TEXT NOT NULL,
    payload         JSONB NOT NULL,
    occurred_on     TIMESTAMPTZ NOT NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at    TIMESTAMPTZ NULL,
    retry_count     INTEGER NOT NULL DEFAULT 0,
    last_error      TEXT NULL,
    source_module   TEXT NOT NULL DEFAULT ''
);

CREATE INDEX IF NOT EXISTS ix_outbox_unprocessed
    ON shared.outbox_messages (created_at ASC)
    WHERE processed_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_outbox_processed_cleanup
    ON shared.outbox_messages (processed_at)
    WHERE processed_at IS NOT NULL;

-- Events that stopped after 5 quick tries, before these columns existed, stay stopped.
-- scripts/replay-failed-events.sql runs them again.
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'shared' AND table_name = 'outbox_messages' AND column_name = 'failed_at'
    ) THEN
        ALTER TABLE shared.outbox_messages
            ADD COLUMN next_attempt_at TIMESTAMPTZ NULL,
            ADD COLUMN failed_at       TIMESTAMPTZ NULL;

        UPDATE shared.outbox_messages
        SET failed_at = NOW()
        WHERE processed_at IS NULL AND retry_count >= 5;
    END IF;
END $$;
