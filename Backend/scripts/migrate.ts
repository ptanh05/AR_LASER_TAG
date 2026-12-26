import pg from "pg";
import { migrate } from "../src/migrate.ts";

const connectionString = process.env.DATABASE_URL_UNPOOLED;
if (!connectionString) throw new Error("Thiếu DATABASE_URL_UNPOOLED. Chạy: neon env pull");

const client = new pg.Client({ connectionString });
await client.connect();
try {
  const applied = await migrate(client);
  console.log(applied.length ? `Đã chạy: ${applied.join(", ")}` : "Database đã ở bản mới nhất.");
} finally {
  await client.end();
}
