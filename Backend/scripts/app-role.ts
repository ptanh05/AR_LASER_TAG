import { randomBytes } from "node:crypto";
import { readFile, writeFile } from "node:fs/promises";
import pg from "pg";

// Đặt mật khẩu mới cho app_user rồi ghi APP_DATABASE_URL vào .env.local. Chạy lại là đổi mật khẩu, sau đó phải deploy lại.
const { DATABASE_URL, DATABASE_URL_UNPOOLED } = process.env;
if (!DATABASE_URL || !DATABASE_URL_UNPOOLED) throw new Error("Thiếu DATABASE_URL. Chạy: neon env pull");

const envFile = new URL("../.env.local", import.meta.url);
const password = randomBytes(32).toString("hex");
const client = new pg.Client({ connectionString: DATABASE_URL_UNPOOLED });
await client.connect();
try {
  await client.query(`ALTER ROLE app_user LOGIN PASSWORD '${password}'`);
} finally {
  await client.end();
}

const url = new URL(DATABASE_URL);
url.username = "app_user";
url.password = password;
const others = (await readFile(envFile, "utf8")).split(/\r?\n/).filter((line) => line && !line.startsWith("APP_DATABASE_URL="));
await writeFile(envFile, [...others, `APP_DATABASE_URL="${url}"`, ""].join("\n"));
console.log("Đã đặt mật khẩu mới cho app_user và ghi vào .env.local.");
