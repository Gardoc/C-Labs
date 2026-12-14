-- History database: truant_history_db.

CREATE TABLE day_results
(
    semester_id BIGINT NOT NULL,
    day_number INTEGER NOT NULL CHECK (day_number > 0),
    subject VARCHAR(50) NOT NULL,
    was_asked BOOLEAN NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_history_day_results PRIMARY KEY (semester_id, day_number, subject)
);

CREATE INDEX ix_history_day_results_semester_day ON day_results (semester_id, day_number);

CREATE TABLE history_queue
(
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    semester_id BIGINT NOT NULL,
    day_number INTEGER NOT NULL CHECK (day_number > 0),
    subject VARCHAR(50) NOT NULL,
    was_asked BOOLEAN NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_history_queue_message UNIQUE (semester_id, day_number, subject)
);

CREATE INDEX ix_history_queue_order ON history_queue (id);
