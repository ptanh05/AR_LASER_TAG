import assert from "node:assert/strict";
import { randomBytes, randomUUID } from "node:crypto";
import { after, before, beforeEach, test } from "node:test";
import pg from "pg";
import { createApp } from "../src/app.ts";
import limits from "../src/limits.json" with { type: "json" };
import { migrate } from "../src/migrate.ts";

// Mỗi lần chạy dùng một schema tạm riêng, nên không đụng dữ liệu thật.
const schema = `test_${randomBytes(6).toString("hex")}`;
const pool = new pg.Pool({ connectionString: process.env.DATABASE_URL_UNPOOLED, max: 5, options: `-c search_path=${schema}` });
// API chạy bằng app_user như khi lên mạng, để thiếu quyền là test báo ngay. Pooler không nhận options nên phải nối thẳng.
const appPool = new pg.Pool({ connectionString: process.env.APP_DATABASE_URL?.replace("-pooler.", "."), max: 5, options: `-c search_path=${schema}` });
const app = createApp(appPool, { maxNewPlayersPerHour: 5 });
const mode = limits.modes[0]!;

before(async () => {
  await pool.query(`CREATE SCHEMA ${schema}`);
  const client = await pool.connect();
  try {
    assert.ok((await migrate(client)).length > 0);
    assert.deepEqual(await migrate(client), [], "chạy lại không làm gì");
  } finally {
    client.release();
  }
  const { rows } = await pool.query("SELECT to_regclass('players')::regclass::text AS name, current_schema() AS schema");
  assert.equal(rows[0].schema, schema);
});
beforeEach(() => pool.query("TRUNCATE players CASCADE"));
after(async () => {
  await appPool.end();
  await pool.query(`DROP SCHEMA ${schema} CASCADE`);
  await pool.end();
});

async function call(method: string, path: string, options: { token?: string; body?: unknown } = {}) {
  const response = await app.request(path, {
    method,
    headers: { "content-type": "application/json", ...(options.token && { authorization: `Bearer ${options.token}` }) },
    ...(options.body !== undefined && { body: typeof options.body === "string" ? options.body : JSON.stringify(options.body) }),
  });
  const text = await response.text();
  return { status: response.status, retryAfter: response.headers.get("retry-after"), body: text ? JSON.parse(text) : null };
}

async function join(): Promise<{ token: string; name: string }> {
  const created = await call("POST", "/players", { body: { avatar: 1 } });
  assert.equal(created.status, 201);
  return created.body;
}

const match = (score: number, change: object = {}) =>
  ({ matchId: randomUUID(), mode: mode.id, score, shots: 200, hits: 100, kills: 12, bossDefeated: false, ...change });
const submit = (token: string, body: object) => call("POST", "/scores", { token, body });
const letTimePass = () => pool.query("UPDATE players SET last_submit = last_submit - interval '1 hour'");

test("tài khoản của API không sửa được cấu trúc hay cột nhạy cảm", async () => {
  const { rows } = await appPool.query("SELECT current_user AS name");
  assert.equal(rows[0].name, "app_user");
  for (const sql of [
    "DROP TABLE players",
    "TRUNCATE players CASCADE",
    `CREATE TABLE ${schema}.extra (id INT)`,
    "CREATE TABLE public.extra (id INT)",
    "UPDATE players SET token_hash = token_hash",
    "DELETE FROM best_scores",
    "SELECT * FROM schema_migrations",
    "CREATE ROLE intruder",
  ])
    await assert.rejects(appPool.query(sql), { code: "42501" }, sql);
});

test("tạo người chơi: database chỉ giữ bản băm của khóa", async () => {
  const player = await join();
  assert.match(player.token, /^[A-Za-z0-9_-]{43}$/);
  assert.match(player.name, / \d{4}$/);
  const { rows } = await pool.query("SELECT to_jsonb(p)::text AS row FROM players p");
  assert.equal(rows.length, 1);
  assert.ok(!rows[0].row.includes(player.token));
});

test("ảnh đại diện sai hoặc JSON hỏng bị từ chối", async () => {
  for (const body of [{}, { avatar: -1 }, { avatar: limits.avatarCount }, { avatar: "1" }, "{", "null", "[]"])
    assert.equal((await call("POST", "/players", { body })).status, 400, JSON.stringify(body));
  assert.equal((await call("POST", "/players", { body: { avatar: 1, junk: "x".repeat(3000) } })).status, 413);
});

test("quá nhiều người chơi mới trong một giờ thì tạm ngừng nhận", async () => {
  for (let i = 0; i < 5; i++) await join();
  const refused = await call("POST", "/players", { body: { avatar: 1 } });
  assert.equal(refused.status, 429);
  assert.ok(Number(refused.retryAfter) > 0);
});

test("chỉ giữ điểm cao nhất và xếp hạng đúng", async () => {
  const [a, b, c] = [await join(), await join(), await join()];
  assert.deepEqual((await submit(a.token, match(2000))).body, { me: { rank: 1, score: 2000 } });
  assert.deepEqual((await submit(b.token, match(3000))).body, { me: { rank: 1, score: 3000 } });
  assert.deepEqual((await submit(c.token, match(2000))).body, { me: { rank: 3, score: 2000 } }, "bằng điểm thì người trước đứng trên");
  await letTimePass();
  assert.deepEqual((await submit(b.token, match(500))).body, { me: { rank: 1, score: 3000 } });
  assert.deepEqual((await submit(a.token, match(3500))).body, { me: { rank: 1, score: 3500 } });

  const board = await call("GET", `/leaderboard/${mode.id}`, { token: c.token });
  assert.deepEqual(board.body.top.map((row: { name: string; score: number }) => [row.name, row.score]), [[a.name, 3500], [b.name, 3000], [c.name, 2000]]);
  assert.deepEqual(board.body.me, { rank: 3, score: 2000 });
  assert.deepEqual(Object.keys(board.body.top[0]).sort(), ["avatar", "name", "score"], "không lộ mã người chơi");
  assert.equal((await call("GET", `/leaderboard/${mode.id}`)).body.me, null);
});

test("gửi lại cùng trận chỉ tính một lần, trận khác phải đợi", async () => {
  const { token } = await join();
  const first = match(2000);
  assert.equal((await submit(token, first)).status, 200);
  assert.deepEqual((await submit(token, { ...first, score: 2500 })).body, { me: { rank: 1, score: 2000 } });
  const early = await submit(token, match(2500));
  assert.equal(early.status, 429);
  assert.ok(Number(early.retryAfter) > 0 && Number(early.retryAfter) <= mode.durationSeconds);
});

test("gửi nhiều trận cùng lúc chỉ một trận lọt", async () => {
  const { token } = await join();
  const results = await Promise.all([2000, 2100, 2200, 2300].map((score) => submit(token, match(score))));
  assert.deepEqual(results.map((result) => result.status).sort(), [200, 429, 429, 429]);
});

test("điểm vô lý không vào bảng và không làm mất lượt", async () => {
  const { token } = await join();
  assert.equal((await submit(token, match(999_999_999))).status, 422);
  assert.equal((await submit(token, { ...match(2000), mode: "free" })).status, 400);
  assert.equal((await submit(token, match(2000))).status, 200);
});

test("khóa sai bị từ chối", async () => {
  const wrong = randomBytes(32).toString("base64url");
  for (const token of [wrong, "abc", "' OR 1=1 --"]) {
    assert.equal((await submit(token, match(2000))).status, 401);
    assert.equal((await call("DELETE", "/players/me", { token })).status, 401);
  }
  assert.equal((await call("POST", "/scores", { body: match(2000) })).status, 401);
});

test("xóa người chơi là xóa cả điểm, và chỉ xóa đúng người", async () => {
  const [a, b] = [await join(), await join()];
  await submit(a.token, match(2000));
  await submit(b.token, match(1500));
  assert.equal((await call("DELETE", "/players/me", { token: a.token })).status, 204);
  const board = await call("GET", `/leaderboard/${mode.id}`, { token: a.token });
  assert.deepEqual(board.body.top.map((row: { name: string }) => row.name), [b.name]);
  assert.equal(board.body.me, null);
  assert.equal((await submit(a.token, match(2000))).status, 401);
});

test("đường dẫn và chế độ lạ trả về 404", async () => {
  assert.equal((await call("GET", "/leaderboard/free")).status, 404);
  assert.equal((await call("GET", "/admin")).status, 404);
});

test("mất database thì báo 503 mà không lộ chi tiết", async () => {
  const dead = createApp(new pg.Pool({ host: "127.0.0.1", port: 1 }));
  const response = await dead.request(`/leaderboard/${mode.id}`);
  assert.equal(response.status, 503);
  assert.deepEqual(await response.json(), { error: "unavailable" });
});
