import { readdir, readFile } from "node:fs/promises";
import type { ClientBase } from "pg";

const folder = new URL("../migrations/", import.meta.url);

/** Chạy các file SQL chưa chạy, theo thứ tự tên. Trả về tên những file vừa chạy. */
export async function migrate(client: ClientBase): Promise<string[]> {
  const files = (await readdir(folder)).filter((name) => name.endsWith(".sql")).sort();
  const applied: string[] = [];

  await client.query("BEGIN");
  try {
    await client.query("CREATE TABLE IF NOT EXISTS schema_migrations (name TEXT PRIMARY KEY, applied_at TIMESTAMPTZ NOT NULL DEFAULT now())");
    await client.query("LOCK TABLE schema_migrations IN EXCLUSIVE MODE");
    const { rows } = await client.query<{ name: string }>("SELECT name FROM schema_migrations");
    const done = new Set(rows.map((row) => row.name));
    for (const name of files) {
      if (done.has(name)) continue;
      await client.query(await readFile(new URL(name, folder), "utf8"));
      await client.query("INSERT INTO schema_migrations (name) VALUES ($1)", [name]);
      applied.push(name);
    }
    await client.query("COMMIT");
    return applied;
  } catch (error) {
    await client.query("ROLLBACK");
    throw error;
  }
}
