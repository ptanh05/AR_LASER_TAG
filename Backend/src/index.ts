import { attachDatabasePool } from "@neon/functions";
import { parseEnv } from "@neon/env";
import pg from "pg";
import config from "../neon.ts";
import { createApp } from "./app.ts";

const { postgres } = parseEnv(config, ["DATABASE_URL"]);
const pool = new pg.Pool({ connectionString: postgres.databaseUrl, max: 5 });
attachDatabasePool(pool);

export default createApp(pool);
