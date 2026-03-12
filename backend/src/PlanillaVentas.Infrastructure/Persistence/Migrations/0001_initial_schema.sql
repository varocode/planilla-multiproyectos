-- Baseline migration 0001 for ventas multiproyectos MVP.
-- OQ-01..OQ-06 locked with A/A/A/A/A/A.

BEGIN;

CREATE TABLE IF NOT EXISTS users (
    user_id uuid PRIMARY KEY,
    username varchar(120) NOT NULL UNIQUE,
    role varchar(40) NOT NULL CHECK (role IN ('Admin', 'Supervisor', 'Agent', 'Verifier')),
    is_active boolean NOT NULL DEFAULT true,
    created_at_utc timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS projects (
    project_id uuid PRIMARY KEY,
    name varchar(160) NOT NULL,
    is_active boolean NOT NULL DEFAULT false,
    duplicate_rule varchar(40),
    created_at_utc timestamptz NOT NULL,
    CONSTRAINT projects_duplicate_rule_allowed CHECK (
        duplicate_rule IS NULL OR duplicate_rule IN ('Document', 'DocumentPhone', 'PhoneName')
    ),
    CONSTRAINT projects_active_requires_rule CHECK (
        is_active = false OR duplicate_rule IS NOT NULL
    )
);

CREATE TABLE IF NOT EXISTS user_project_assignments (
    user_id uuid NOT NULL REFERENCES users(user_id),
    project_id uuid NOT NULL REFERENCES projects(project_id),
    assigned_at_utc timestamptz NOT NULL,
    PRIMARY KEY (user_id, project_id)
);

CREATE TABLE IF NOT EXISTS sales (
    sale_id uuid PRIMARY KEY,
    project_id uuid NOT NULL REFERENCES projects(project_id),
    created_by_user_id uuid NOT NULL REFERENCES users(user_id),
    full_name varchar(180) NOT NULL,
    document_id varchar(64) NOT NULL,
    phone varchar(32) NOT NULL,
    email varchar(180),
    sale_date date NOT NULL,
    state varchar(40) NOT NULL CHECK (state IN ('PendingVerification', 'Approved', 'Rejected', 'Corrected', 'Cancelled')),
    agent_notes varchar(1200),
    created_at_utc timestamptz NOT NULL,
    updated_at_utc timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS audit_events (
    event_id uuid PRIMARY KEY,
    project_id uuid,
    actor_user_id uuid NOT NULL REFERENCES users(user_id),
    action varchar(80) NOT NULL,
    entity_type varchar(80) NOT NULL,
    entity_id uuid NOT NULL,
    before_json jsonb,
    after_json jsonb,
    occurred_at_utc timestamptz NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_sales_project_document
    ON sales (project_id, document_id);

CREATE INDEX IF NOT EXISTS ix_sales_project_document_phone
    ON sales (project_id, document_id, phone);

CREATE INDEX IF NOT EXISTS ix_sales_project_phone_name
    ON sales (project_id, phone, full_name);

CREATE INDEX IF NOT EXISTS ix_sales_project_sale_date
    ON sales (project_id, sale_date);

CREATE INDEX IF NOT EXISTS ix_sales_project_state
    ON sales (project_id, state);

CREATE INDEX IF NOT EXISTS ix_audit_events_project_occurred_at
    ON audit_events (project_id, occurred_at_utc DESC);

CREATE INDEX IF NOT EXISTS ix_audit_events_actor_occurred_at
    ON audit_events (actor_user_id, occurred_at_utc DESC);

COMMIT;
