import { defineConfig } from "@neon/config/v1";

// Neon tự đưa chuỗi kết nối của chủ database vào hàm; ghi đè để API chỉ cầm tài khoản bị giới hạn quyền.
const appDatabase = { value: process.env.APP_DATABASE_URL, required: true } as const;

export default defineConfig({
  auth: false,
  // Có khai báo này thì `neon deploy` đưa API lên một địa chỉ công khai.
  functions: {
    leaderboard: {
      name: "Bảng xếp hạng AR Laser Tag",
      source: "src/index.ts",
      env: { DATABASE_URL: appDatabase, DATABASE_URL_UNPOOLED: appDatabase },
    },
  },
  // Nhánh thử tự xóa sau 7 ngày.
  branch: (branch) => (branch.isDefault || branch.exists ? {} : { ttl: "7d" }),
});
