import { createHash, randomBytes } from "node:crypto";
import { Hono, type Context } from "hono";
import { bodyLimit } from "hono/body-limit";
import type { Pool } from "pg";
import { randomName } from "./names.ts";
import { findMode, isAvatar, isPlausible, readReport } from "./rules.ts";

const TOP_SIZE = 50;
const MAX_BODY_BYTES = 2048;

type Status = 400 | 401 | 404 | 413 | 422 | 429 | 503;

export interface AppOptions {
  /** Trần số người chơi mới mỗi giờ của cả hệ thống: Neon Functions không cho biết IP đáng tin để chặn từng nơi. */
  maxNewPlayersPerHour: number;
}

export function createApp(pool: Pool, options: AppOptions = { maxNewPlayersPerHour: 300 }): Hono {
  const app = new Hono();

  app.use(bodyLimit({ maxSize: MAX_BODY_BYTES, onError: (c) => fail(c, 413, "too_large") }));
  app.notFound((c) => fail(c, 404, "not_found"));
  app.onError((error, c) => {
    console.error(`[ARLT] ${c.req.method} ${c.req.path}: ${error.message}`);
    return fail(c, 503, "unavailable", 30);
  });

  app.get("/", (c) => c.json({ ok: true }));

  app.post("/players", async (c) => {
    const body = await readJson(c);
    if (!isAvatar(body?.avatar)) return fail(c, 400, "bad_request");

    const token = randomBytes(32).toString("base64url");
    const name = randomName();
    const { rowCount } = await pool.query(
      `INSERT INTO players (token_hash, display_name, avatar)
       SELECT $1, $2, $3
       WHERE (SELECT count(*) FROM players WHERE created_at > now() - interval '1 hour') < $4`,
      [hashOf(token), name, body.avatar, options.maxNewPlayersPerHour],
    );
    if (!rowCount) return fail(c, 429, "too_many_players", 3600);
    return c.json({ token, name, avatar: body.avatar }, 201);
  });

  app.delete("/players/me", async (c) => {
    const hash = tokenHash(c);
    if (!hash) return fail(c, 401, "bad_token");
    const { rowCount } = await pool.query("DELETE FROM players WHERE token_hash = $1", [hash]);
    return rowCount ? c.body(null, 204) : fail(c, 401, "bad_token");
  });

  app.post("/scores", async (c) => {
    const hash = tokenHash(c);
    if (!hash) return fail(c, 401, "bad_token");
    const report = readReport(await readJson(c));
    if (!report) return fail(c, 400, "bad_request");
    if (!isPlausible(report)) return fail(c, 422, "implausible");

    const client = await pool.connect();
    let broken = false;
    try {
      await client.query("BEGIN");
      const { rows } = await client.query<{ id: string; repeated: boolean; wait: number }>(
        `SELECT id, last_match_id IS NOT DISTINCT FROM $2 AS repeated,
                COALESCE(CEIL(EXTRACT(EPOCH FROM last_submit + make_interval(secs => $3) - now())), 0)::int AS wait
         FROM players WHERE token_hash = $1 FOR UPDATE`,
        [hash, report.matchId, report.mode.durationSeconds],
      );
      const player = rows[0];
      if (!player) {
        await client.query("ROLLBACK");
        return fail(c, 401, "bad_token");
      }
      if (!player.repeated) {
        if (player.wait > 0) {
          await client.query("ROLLBACK");
          return fail(c, 429, "too_soon", player.wait);
        }
        await client.query("UPDATE players SET last_submit = now(), last_match_id = $2 WHERE id = $1", [player.id, report.matchId]);
        await client.query(
          `INSERT INTO best_scores (player_id, mode_id, score) VALUES ($1, $2, $3)
           ON CONFLICT (player_id, mode_id) DO UPDATE SET score = EXCLUDED.score, created_at = now()
           WHERE EXCLUDED.score > best_scores.score`,
          [player.id, report.mode.id, report.score],
        );
      }
      await client.query("COMMIT");
    } catch (error) {
      // Bỏ hẳn kết nối, vì giao dịch dở dang không được quay lại pool.
      broken = true;
      throw error;
    } finally {
      client.release(broken);
    }
    return c.json({ me: await rankOf(pool, hash, report.mode.id) });
  });

  app.get("/leaderboard/:mode", async (c) => {
    const mode = findMode(c.req.param("mode"));
    if (!mode) return fail(c, 404, "not_found");
    const hash = tokenHash(c);
    const [top, me] = await Promise.all([
      pool.query(
        `SELECT p.display_name AS name, p.avatar, s.score
         FROM best_scores s JOIN players p ON p.id = s.player_id
         WHERE s.mode_id = $1 ORDER BY s.score DESC, s.created_at, s.player_id LIMIT $2`,
        [mode.id, TOP_SIZE],
      ),
      hash ? rankOf(pool, hash, mode.id) : null,
    ]);
    return c.json({ mode: mode.id, top: top.rows, me });
  });

  return app;
}

async function rankOf(pool: Pool, hash: Buffer, modeId: string): Promise<{ rank: number; score: number } | null> {
  const { rows } = await pool.query<{ rank: number; score: number }>(
    `SELECT mine.score, 1 + (
         SELECT count(*) FROM best_scores s WHERE s.mode_id = mine.mode_id
           AND (s.score > mine.score OR (s.score = mine.score AND (s.created_at, s.player_id) < (mine.created_at, mine.player_id)))
       )::int AS rank
     FROM best_scores mine JOIN players p ON p.id = mine.player_id
     WHERE p.token_hash = $1 AND mine.mode_id = $2`,
    [hash, modeId],
  );
  return rows[0] ?? null;
}

const hashOf = (token: string): Buffer => createHash("sha256").update(token).digest();

/** Bản băm của khóa trong header Authorization, hoặc null nếu header thiếu hay sai dạng. */
function tokenHash(c: Context): Buffer | null {
  const match = /^Bearer ([A-Za-z0-9_-]{43})$/.exec(c.req.header("authorization") ?? "");
  return match ? hashOf(match[1]!) : null;
}

async function readJson(c: Context): Promise<Record<string, unknown> | null> {
  try {
    const body: unknown = await c.req.json();
    return typeof body === "object" ? (body as Record<string, unknown> | null) : null;
  } catch (error) {
    if (error instanceof SyntaxError) return null;
    throw error;
  }
}

function fail(c: Context, status: Status, error: string, retryAfterSeconds?: number): Response {
  if (retryAfterSeconds) c.header("Retry-After", String(retryAfterSeconds));
  return c.json({ error }, status);
}
