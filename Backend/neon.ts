import { defineConfig } from "@neon/config/v1";

export default defineConfig({
  auth: false,
  // Có khai báo này thì `neon deploy` đưa API lên một địa chỉ công khai.
  functions: {
    leaderboard: {
      name: "Bảng xếp hạng AR Laser Tag",
      source: "src/index.ts",
    },
  },
  // Nhánh thử tự xóa sau 7 ngày.
  branch: (branch) => (branch.isDefault || branch.exists ? {} : { ttl: "7d" }),
});
