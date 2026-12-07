-- Tables of MGremy.Platform.Messaging.Brighter. Run this script in a migration of the application: the package never
-- creates them. Running it again changes nothing.

CREATE SCHEMA IF NOT EXISTS messaging;

-- The outbox of Brighter 10.8.2, exactly as PostgreSqlOutboxBuilder.GetDDL writes it
CREATE TABLE IF NOT EXISTS "messaging"."outbox"
(
    Id bigserial PRIMARY KEY,
    MessageId character varying(255) UNIQUE NOT NULL,
    Topic character varying(255) NULL,
    MessageType character varying(32) NULL,
    Timestamp timestamptz NULL,
    CorrelationId character varying(255) NULL,
    ReplyTo character varying(255) NULL,
    ContentType character varying(128) NULL,
    PartitionKey character varying(128) NULL,
    WorkflowId character varying(255) NULL,
    JobId character varying(255) NULL,
    Dispatched timestamptz NULL,
    HeaderBag text NULL,
    Body text NULL,
    Source character varying (255) NULL,
    Type character varying (255) NULL,
    DataSchema character varying (255) NULL,
    Subject character varying (255) NULL,
    TraceParent character varying (255) NULL,
    TraceState character varying (255) NULL,
    Baggage text NULL,
    DataRef character varying (255) NULL,
    CausationId character varying (255) NULL,
    SpecVersion character varying (255) NULL
);
CREATE INDEX IF NOT EXISTS idx_outbox_causationid ON "messaging"."outbox" (causationid);

-- One row for each message handled by each queue, committed with the work of the handler
CREATE TABLE IF NOT EXISTS messaging.inbox
(
    message_id text NOT NULL,
    queue text NOT NULL,
    handled_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (message_id, queue)
);
CREATE INDEX IF NOT EXISTS idx_inbox_handled_at ON messaging.inbox (handled_at);

-- The queues the Workers created: AMQP cannot list them, and the queue of a disabled module must be found again
CREATE TABLE IF NOT EXISTS messaging.known_queues
(
    queue text PRIMARY KEY,
    exchange text NOT NULL,
    routing_key text NOT NULL
);
