# Kế hoạch M10 — Bảng xếp hạng chung trên Neon

**Trạng thái:** Chờ Developer duyệt. Chưa viết code, chưa có database.

## Mục tiêu

Người chơi thấy điểm luyện tập của mình so với những người khác. Game vẫn chơi được đầy đủ khi không có mạng.

Chơi một mình và chơi chung Wi-Fi không cần database. Chỉ bảng xếp hạng chung và lưu tiến trình trên mạng mới cần. M10 làm bảng xếp hạng trước, vì đây là phần người chơi thấy được.

## Phương án

```
Game trên điện thoại ──HTTPS──▶ Neon Functions (API) ──▶ Neon Postgres
```

- **Game không bao giờ giữ chuỗi kết nối database.** Ai cũng giải nén được APK, nên chuỗi kết nối nằm trong đó là mất cả database. Game chỉ biết địa chỉ API, và địa chỉ này không phải bí mật.
- **API chạy trên Neon Functions**, nên chỉ cần một tài khoản. Neon tự đưa `DATABASE_URL` vào hàm. Dịch vụ này ra bản chính thức tháng 9/2026 và có vùng Singapore ([tài liệu](https://neon.com/docs/compute/functions/overview)).
- **API viết bằng TypeScript thuần**, không dùng tính năng riêng của Neon ngoài `DATABASE_URL`. Khi cần thì chuyển sang Cloudflare Workers hoặc Vercel mà không phải viết lại.

Gói miễn phí tra ngày 26/12/2026 ([bảng giá](https://neon.com/pricing)): không cần thẻ, 1 GB dữ liệu, 100 CU-giờ và 1 triệu lượt gọi hàm mỗi tháng. Database ngủ sau 5 phút không dùng, nên lượt gọi đầu tiên sau đó chậm hơn.

## Tài khoản

Không bắt đăng ký. Khi người chơi bật bảng xếp hạng lần đầu, máy chủ tạo một mã người chơi và một khóa ngẫu nhiên 256 bit.

- Khóa chỉ gửi về máy một lần. Database chỉ giữ bản băm SHA-256.
- Game lưu khóa trong thư mục riêng của ứng dụng và không đưa vào bản sao lưu Android.
- Không gửi mã thiết bị hay email.
- Gỡ game là mất tài khoản. Liên kết Google để giữ tài khoản thì làm sau, nếu cần.
- Có nút **Xóa dữ liệu trên mạng** trong Cài đặt, xóa thật ngay lập tức. Google Play còn đòi một trang web để yêu cầu xóa ([quy định](https://support.google.com/googleplay/android-developer/answer/13327111)); trang này làm cùng M14.

Tên trên bảng xếp hạng là tên game tự đặt từ danh sách có sẵn kèm số, ví dụ "Xạ Thủ 4821". Nếu cho hiện tên tự gõ thì phải có thêm phần báo cáo và duyệt tên.

## Chống gian lận

Luyện tập chạy hoàn toàn trên máy người chơi, nên máy chủ **không thể chứng minh** một điểm là thật. Máy chủ chỉ chặn được điểm vô lý:

| Kiểm tra | Cách tính |
|---|---|
| Số phát bắn | Không quá tốc độ bắn cao nhất × thời gian trận, cộng 10% |
| Số phát trúng | Không quá số phát bắn |
| Điểm | Không quá sát thương tối đa của số phát trúng + số mục tiêu hạ × điểm mục tiêu cao nhất × hệ số chuỗi 3 |
| Thời gian | Hai lần nộp phải cách nhau ít nhất một trận |
| Nộp lại | Mỗi trận có một mã; nộp hai lần chỉ tính một |

Các giới hạn lấy từ ScriptableObject của game qua một lệnh xuất ra file JSON. Như vậy đổi thông số súng thì máy chủ đổi theo.

Vì vậy bảng xếp hạng chỉ để vui, không trao thưởng. Điểm đấu với bạn bè không lên bảng, vì máy chủ phòng cũng là máy của người chơi. Tiêu chí cũ của M10 "client bị sửa không ghi được điểm giả" được đổi thành "client bị sửa không ghi được điểm vượt giới hạn".

## Dữ liệu

```sql
CREATE TABLE players (
    id           UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    token_hash   BYTEA NOT NULL UNIQUE,
    display_name TEXT NOT NULL,
    avatar       SMALLINT NOT NULL DEFAULT 0,
    last_submit  TIMESTAMPTZ,
    created_at   TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Mỗi người một dòng cho mỗi chế độ: chỉ giữ điểm cao nhất.
CREATE TABLE best_scores (
    player_id  UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    mode_id    TEXT NOT NULL CHECK (mode_id IN ('timed_60', 'timed_120', 'timed_180')),
    score      INT  NOT NULL CHECK (score > 0),
    match_id   UUID NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (player_id, mode_id)
);
CREATE INDEX best_scores_rank ON best_scores (mode_id, score DESC);
```

| API | Việc |
|---|---|
| `POST /players` | Tạo người chơi, trả về khóa. Giới hạn số lần theo địa chỉ mạng |
| `DELETE /players/me` | Xóa người chơi và mọi điểm |
| `POST /scores` | Nộp điểm một trận có tính giờ |
| `GET /leaderboard/{mode}` | 50 người đầu bảng, và hạng của mình nếu có khóa |

Hàm dùng một tài khoản database chỉ có quyền trên hai bảng này, không dùng tài khoản chủ.

## File sẽ tạo và sửa

| Chỗ | Nội dung |
|---|---|
| `Backend/` (mới, ngoài `Assets`) | API, file SQL, test |
| `Scripts/Core/ILeaderboardService.cs` | Giao diện để UI không biết đến mạng |
| `Scripts/Online/` (assembly mới) | Gọi API bằng `UnityWebRequest`, hàng chờ khi mất mạng |
| Bảng xếp hạng, Cài đặt, `vi.txt` | Thẻ **Trên mạng**, công tắc bật, nút xóa |
| `PRIVACY_POLICY.md`, `privacy.txt`, `STORE_LISTING.md` | Hiện đang nói game không gửi dữ liệu; phải sửa trước khi bật tính năng |

**Package Unity cần cài:** không. **Asset cần tải:** không. Phần `Backend` cần thư viện npm: `hono`, `@neondatabase/serverless`, `typescript`, công cụ dòng lệnh `neon`.

## Kiểm thử

- API: test từng luật kiểm tra điểm, khóa sai, nộp trùng và xóa tài khoản, trên một nhánh thử của Neon.
- Game: máy chủ giả cho test EditMode và PlayMode; mất mạng, máy chủ lỗi và máy chủ chậm không được làm hỏng trận.
- Điện thoại thật: nộp điểm qua 4G, tắt mạng rồi bật lại.

## Rủi ro

| Rủi ro | Cách xử lý |
|---|---|
| Người khác gọi API liên tục làm hết gói miễn phí | Giới hạn lượt gọi; hết gói thì bảng xếp hạng tạm dừng, game vẫn chơi được |
| Lộ khóa database | Khóa chỉ nằm trên Neon và file `.env` đã bị Git bỏ qua |
| Điểm giả nhưng nằm trong giới hạn | Không chặn hết được; có lệnh xóa tay |

## Developer phải tự làm

1. Tạo tài khoản ở neon.com, chọn vùng **AWS Singapore**.
2. Tạo một project tên `ar-laser-tag`.
3. Đăng nhập công cụ `neon` trên máy này khi được hướng dẫn. Không gửi mật khẩu hay chuỗi kết nối vào khung chat.
