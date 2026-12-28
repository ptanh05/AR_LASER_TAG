# Kế hoạch M10 — Bảng xếp hạng chung trên Neon

**Trạng thái ngày 26/12/2026:** Máy chủ đang chạy công khai tại `https://br-summer-sun-br2hcay8-leaderboard.compute.c-6.ap-southeast-1.aws.neon.tech`. Game đã có thẻ **Trên mạng**; chạy trong Unity Editor, phần mạng của game đã gửi điểm, tải bảng và xóa được trên máy chủ thật. Chưa thử trên điện thoại thật.

**Thay đổi ngày 28/12/2026:** thẻ này đổi tên thành **Mọi người**, là thẻ mở sẵn, và ai cũng xem được dù chưa tham gia. Game hỏi một lần sau ván tính giờ đầu tiên có điểm; đồng ý thì điểm cao đã lưu trên máy được gửi luôn. Màn hình kết quả báo hạng trong tất cả người chơi. Máy chủ không phải sửa.

| Phần | Trạng thái |
|---|---|
| Project Neon `ar-laser-tag`, Singapore, Postgres 18 | Xong |
| Bảng dữ liệu và API trong `Backend/` | Xong, 16 bài kiểm tra đạt |
| Tài khoản database ít quyền cho API | Xong: `app_user` |
| Đưa API lên địa chỉ công khai | Xong, Developer đồng ý ngày 26/12/2026 |
| Thẻ **Trên mạng** trong game, chính sách riêng tư | Xong |
| Gửi điểm từ điện thoại thật | Chưa thử |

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

Không bắt đăng ký. Khi người chơi tham gia bảng xếp hạng lần đầu, máy chủ tạo một mã người chơi và một khóa ngẫu nhiên 256 bit.

- Khóa chỉ gửi về máy một lần. Database chỉ giữ bản băm SHA-256.
- Game lưu khóa trong thư mục riêng của ứng dụng và không đưa vào bản sao lưu Android.
- Không gửi mã thiết bị hay email.
- Gỡ game là mất khóa, nhưng tên và điểm vẫn còn trên máy chủ; phải rời bảng xếp hạng trước khi gỡ hoặc gửi email. Liên kết Google để giữ tài khoản thì làm sau, nếu cần.
- Tắt công tắc **Bảng xếp hạng chung** trong Cài đặt là xóa thật trên máy chủ, nên không cần nút xóa riêng. Nút **Xóa dữ liệu** cũng xóa cả phần trên mạng. Đang mất mạng thì game nhớ và xóa khi có mạng lại. Google Play còn đòi một trang web để yêu cầu xóa ([quy định](https://support.google.com/googleplay/android-developer/answer/13327111)); trang này làm cùng M14.

Tên trên bảng xếp hạng là tên game tự đặt từ danh sách có sẵn kèm số, ví dụ "Xạ Thủ 4821". Nếu cho hiện tên tự gõ thì phải có thêm phần báo cáo và duyệt tên.

## Chống gian lận

Luyện tập chạy hoàn toàn trên máy người chơi, nên máy chủ **không thể chứng minh** một điểm là thật. Máy chủ chỉ chặn được điểm vô lý:

| Kiểm tra | Cách tính |
|---|---|
| Số phát bắn | Không quá tốc độ bắn cao nhất × thời gian trận, cộng 10% |
| Số phát trúng | Không quá số phát bắn |
| Điểm | Không quá sát thương tối đa của số phát trúng + số mục tiêu hạ × điểm mục tiêu cao nhất × hệ số chuỗi 3 |
| Số mục tiêu hạ | Không quá số lần mục tiêu kịp xuất hiện lại trong trận |
| Thời gian | Hai lần nộp phải cách nhau ít nhất một trận |
| Nộp lại | Mỗi trận có một mã; nộp hai lần chỉ tính một |

Các giới hạn lấy từ ScriptableObject của game: menu **AR Laser Tag → Xuất giới hạn điểm cho máy chủ** ghi ra `Backend/src/limits.json`. Đổi thông số súng mà quên xuất lại thì một test EditMode báo lỗi.

Giới hạn này còn rộng: trận 60 giây với 200 phát, trúng 100, hạ 12 mục tiêu và boss vẫn được nhận tới khoảng 18.000 điểm.

Vì vậy bảng xếp hạng chỉ để vui, không trao thưởng. Điểm đấu với bạn bè không lên bảng, vì máy chủ phòng cũng là máy của người chơi. Tiêu chí cũ của M10 "client bị sửa không ghi được điểm giả" được đổi thành "client bị sửa không ghi được điểm vượt giới hạn".

## Dữ liệu

Hai bảng, định nghĩa trong `Backend/migrations/001_leaderboard.sql`:

- `players`: bản băm của khóa, tên, ảnh đại diện, lần nộp gần nhất và mã trận gần nhất.
- `best_scores`: điểm cao nhất của mỗi người ở mỗi chế độ. Xóa người chơi thì điểm mất theo.

| API | Việc |
|---|---|
| `POST /players` | Tạo người chơi, trả về khóa. Cả hệ thống nhận tối đa 300 người mới mỗi giờ, vì Neon Functions không cho biết địa chỉ mạng đáng tin của người gọi |
| `DELETE /players/me` | Xóa người chơi và mọi điểm |
| `POST /scores` | Nộp điểm một trận có tính giờ |
| `GET /leaderboard/{mode}` | 50 người đầu bảng, và hạng của mình nếu có khóa |

Hàm dùng một tài khoản database chỉ có quyền trên hai bảng này, không dùng tài khoản chủ.

## File đã tạo và sửa

| Chỗ | Nội dung |
|---|---|
| `Backend/` (mới, ngoài `Assets`) | API, file SQL, test |
| `Scripts/Core/ILeaderboardService.cs` | Giao diện để UI không biết đến mạng |
| `Scripts/Online/` (assembly mới) | Gọi API bằng `UnityWebRequest`, hàng chờ khi mất mạng |
| Bảng xếp hạng, Cài đặt, `vi.txt` | Thẻ **Trên mạng**, công tắc bật và xóa |
| `PRIVACY_POLICY.md`, `privacy.txt`, `STORE_LISTING.md` | Nói rõ game gửi gì khi bật bảng xếp hạng |

**Package Unity cần cài:** không. **Asset cần tải:** không. Phần `Backend` cần thư viện npm: `hono`, `pg`, `typescript`, công cụ dòng lệnh `neon`.

## Chạy máy chủ trên máy tính

Trong thư mục `Backend`:

| Lệnh | Việc |
|---|---|
| `npm install` | Tải thư viện, chạy một lần |
| `neon env pull` | Lấy chuỗi kết nối về `.env.local`; Git bỏ qua file này |
| `npm run build` | Kiểm tra kiểu và biên dịch |
| `npm test` | Chạy bài kiểm tra trên Neon, trong một schema tạm tự xóa |
| `npm run migrate` | Chạy các file SQL mới trong `migrations/` lên database thật |
| `npm run app-role` | Tạo tài khoản database ít quyền cho API, ghi vào `.env.local` |
| `npm run dev` | Mở API ở `http://localhost:8787` |
| `npm run deploy` | Đưa API lên địa chỉ công khai |

Lệnh cuối thay luôn máy chủ mà game đang dùng, nên chỉ chạy sau khi `npm test` đạt. Địa chỉ máy chủ trong game nằm ở `ScriptableObjects/OnlineSettings.asset`.

## Kiểm thử

- API: test từng luật kiểm tra điểm, khóa sai, nộp trùng, nộp cùng lúc, mất database và xóa tài khoản.
- Game: máy chủ giả cho test EditMode và PlayMode; mất mạng, máy chủ lỗi và máy chủ chậm không được làm hỏng trận.
- Điện thoại thật: nộp điểm qua 4G, tắt mạng rồi bật lại.

## Rủi ro

| Rủi ro | Cách xử lý |
|---|---|
| Người khác gọi API liên tục làm hết gói miễn phí | Giới hạn lượt gọi; hết gói thì bảng xếp hạng tạm dừng, game vẫn chơi được |
| Lộ khóa database | Khóa chỉ nằm trên Neon và file `.env` đã bị Git bỏ qua |
| Điểm giả nhưng nằm trong giới hạn | Không chặn hết được; có lệnh xóa tay |
