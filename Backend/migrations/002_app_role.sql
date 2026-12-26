-- Tài khoản mà API dùng: chỉ đụng được các cột cần thiết, không tạo hay xóa bảng.
-- Chưa đăng nhập được cho tới khi chạy `npm run app-role`.
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'app_user') THEN
        CREATE ROLE app_user NOLOGIN;
    END IF;
    EXECUTE format('GRANT USAGE ON SCHEMA %I TO app_user', current_schema());
END $$;

GRANT SELECT, DELETE ON players TO app_user;
GRANT INSERT (token_hash, display_name, avatar) ON players TO app_user;
GRANT UPDATE (last_submit, last_match_id) ON players TO app_user;

GRANT SELECT ON best_scores TO app_user;
GRANT INSERT (player_id, mode_id, score) ON best_scores TO app_user;
GRANT UPDATE (score, created_at) ON best_scores TO app_user;
