-- Teacher database: truant_teacher_db.
-- The same schema is used by six independently running Teacher Service instances.

CREATE TABLE teacher_sessions
(
    semester_id BIGINT NOT NULL,
    subject VARCHAR(50) NOT NULL,
    rule INTEGER NOT NULL CHECK (rule BETWEEN 0 AND 2),
    subject_a VARCHAR(50),
    subject_b VARCHAR(50),
    random_state BIGINT NOT NULL,
    PRIMARY KEY (semester_id, subject),
    CONSTRAINT ck_teacher_session_subjects CHECK (subject_a IS NULL OR subject_a <> subject_b)
);

CREATE INDEX ix_teacher_sessions_semester ON teacher_sessions (semester_id);

CREATE TABLE teacher_answers
(
    semester_id BIGINT NOT NULL,
    day_number INTEGER NOT NULL CHECK (day_number > 0),
    subject VARCHAR(50) NOT NULL,
    was_asked BOOLEAN NOT NULL,
    PRIMARY KEY (semester_id, day_number, subject)
);

CREATE INDEX ix_teacher_answers_semester_day ON teacher_answers (semester_id, day_number);
