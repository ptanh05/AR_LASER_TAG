CREATE TABLE players (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    token_hash    BYTEA NOT NULL UNIQUE CHECK (octet_length(token_hash) = 32),
    display_name  TEXT NOT NULL,
    avatar        SMALLINT NOT NULL,
    last_submit   TIMESTAMPTZ,
    last_match_id UUID,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX players_created ON players (created_at);

-- Mỗi người một dòng cho mỗi chế độ: chỉ giữ điểm cao nhất.
CREATE TABLE best_scores (
    player_id  UUID NOT NULL REFERENCES players (id) ON DELETE CASCADE,
    mode_id    TEXT NOT NULL,
    score      INT NOT NULL CHECK (score > 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (player_id, mode_id)
);
-- Bằng điểm thì người đạt trước đứng trên.
CREATE INDEX best_scores_rank ON best_scores (mode_id, score DESC, created_at);
