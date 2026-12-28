# Hồ sơ Google Play — AR Laser Tag

Nội dung để dán vào Play Console cho bản 0.1.0 (chơi một người, chơi tới 4 người qua cùng mạng Wi-Fi, bảng xếp hạng chung ai cũng xem được, gửi điểm khi người chơi đồng ý). Gửi thêm loại dữ liệu nào thì phải trả lời lại mục 3 và 4.

## 1. Trang giới thiệu

**Tên ứng dụng** (tối đa 30 ký tự): `AR Laser Tag`

**Mô tả ngắn** (tối đa 80 ký tự):

> Biến căn phòng thành đấu trường laser. Bắn mục tiêu, hạ boss bằng AR.

**Mô tả đầy đủ** (tối đa 4.000 ký tự):

> Giơ điện thoại lên và căn phòng của bạn trở thành sân bắn laser.
>
> AR Laser Tag đặt mục tiêu, drone và boss vào ngay không gian thật quanh bạn. Bạn phải tự di chuyển, xoay người và ngắm để bắn trúng.
>
> CÓ GÌ TRONG GAME
> • Sáu khẩu súng: Súng Lục, Súng Trường, Súng Bắn Tỉa, Súng Plasma, Song Súng và Đại Bác Năng Lượng. Mỗi khẩu có tốc độ bắn, tầm bắn và cách nạp đạn riêng.
> • Năm loại mục tiêu: bia đứng, bia trượt, quả cầu bay, drone và hình chiếu lúc ẩn lúc hiện.
> • Boss bật khiên và bắn trả ở nửa sau mỗi ván tính giờ.
> • Ván 1, 2, 3 phút hoặc tập tự do không giới hạn thời gian.
> • Hạ mục tiêu liên tiếp để nhân điểm và phá kỷ lục của chính bạn.
> • Đấu Tự Do: 2 đến 4 người bắn nhau trong cùng một căn phòng, chung mạng Wi-Fi.
> • Đấu Theo Đội: Đội Xanh gặp Đội Cam, điểm tính chung cả đội.
> • Sinh Tồn một mình: vào ngay từ Luyện tập, không cần bạn hay Wi-Fi, robot tới từng đợt, trụ càng lâu càng tốt.
> • Sinh Tồn Đồng Đội: cùng bạn bè chống lại từng đợt robot mạnh dần để giành huy chương.
> • Ba nhiệm vụ mới mỗi ngày, 20 cấp và năm danh hiệu. Cả sáu khẩu súng đều mở sẵn.
> • Bảng xếp hạng chung cho các ván tính giờ: xem 50 người đầu bảng và hạng của bạn trong tất cả người chơi.
> • Lần đầu chơi có hướng dẫn ngắn, bỏ qua được.
> • Có bố cục cho người thuận tay trái.
>
> CẦN CHUẨN BỊ
> • Điện thoại Android 10 trở lên có hỗ trợ Google Play Services for AR.
> • Một khoảng trống ít nhất 2 × 2 mét, đủ sáng.
> • Chơi cùng bạn bè: cần thêm một tấm marker in trên giấy A4. Chơi một mình thì không cần.
>
> CHƠI AN TOÀN
> Dọn trống sân trước khi chơi, không chạy, giữ khoảng cách với người xung quanh và đồ đạc. Trẻ em cần có người lớn đi kèm.
>
> RIÊNG TƯ
> Không cần đăng ký tài khoản, không quảng cáo. Chơi một mình không cần mạng; chơi cùng bạn bè thì các máy gửi thẳng cho nhau qua Wi-Fi. Bảng xếp hạng chung ai cũng xem được; khi bạn đồng ý tham gia, game mới gửi điểm và số ảnh đại diện tới máy chủ, còn tên trên bảng do máy chủ đặt. Rời bảng là xóa. Hình ảnh camera chỉ được xử lý trên điện thoại của bạn.
>
> Ứng dụng này chạy trên Google Play Services for AR (ARCore), do Google cung cấp và tuân theo Chính sách quyền riêng tư của Google.

Chơi một mình không cần marker. Các chế độ chơi cùng bạn bè cần tấm marker để các máy chung một sân, nên trước khi phát hành phải có đường dẫn công khai để tải `Documentation/Print/arena-markers-a4.pdf` và thêm vào mô tả.

**Phân loại:** Trò chơi, Hành động.

## 2. Hình ảnh

| Mục | Yêu cầu của Google | File |
|---|---|---|
| Biểu tượng | 512 × 512, PNG 32 bit, tối đa 1.024 KB | `Store/icon_512.png` |
| Ảnh nổi bật | 1.024 × 500, JPEG hoặc PNG 24 bit | `Store/feature_1024x500.png` |
| Ảnh chụp màn hình | 2 đến 8 ảnh, mỗi cạnh 320 đến 3.840 px, cạnh dài tối đa 2,3 lần cạnh ngắn | **Chưa có.** Phải chụp trên điện thoại thật để thấy đúng cảnh AR |

Màn hình 2424 × 1080 có tỉ lệ 2,24 nên dùng được nguyên ảnh chụp. Nên chụp: đang bắn mục tiêu, boss bật khiên, kho vũ khí, bảng kết quả.

## 3. An toàn dữ liệu (Data safety)

| Câu hỏi | Trả lời | Căn cứ |
|---|---|---|
| Ứng dụng có thu thập hoặc chia sẻ loại dữ liệu nào không? | Có, thu thập | Google định nghĩa thu thập là đưa dữ liệu ra khỏi thiết bị ([nguồn](https://support.google.com/googleplay/android-developer/answer/10787469)). Tên hiển thị được gửi sang máy bạn chơi khi vào phòng; điểm được gửi tới máy chủ khi tham gia bảng xếp hạng chung. Người chỉ xem bảng không gửi dữ liệu nào của mình. Trang này không nói riêng về truyền trong mạng nội bộ, nên chọn cách khai chặt hơn |
| Loại dữ liệu | Thông tin cá nhân → Tên (chơi Wi-Fi) | Google tính cả biệt danh là tên |
| | Thông tin cá nhân → Mã nhận dạng người dùng (bảng xếp hạng) | Khóa ngẫu nhiên và tên do máy chủ đặt |
| | Hoạt động trong ứng dụng → Hành động khác (bảng xếp hạng) | Điểm và số liệu của ván tính giờ |
| Có chia sẻ với bên thứ ba không? | Không | Chỉ gửi khi người chơi tự vào phòng hoặc đồng ý tham gia bảng xếp hạng, là trường hợp được miễn khai. Neon chỉ lưu trữ thay cho nhà phát triển |
| Xử lý tạm thời? | Tên: có. Mã nhận dạng và điểm: không | Tên chỉ giữ trong bộ nhớ khi phòng còn mở; điểm được lưu trên máy chủ cho tới khi xóa |
| Bắt buộc hay tùy chọn? | Tùy chọn | Chỉ gửi khi vào phòng hoặc khi tham gia bảng xếp hạng |
| Mục đích | Chức năng của ứng dụng | |
| Mã hóa khi truyền? | Không | Bảng xếp hạng dùng HTTPS, nhưng khi chơi Wi-Fi các máy gửi thẳng cho nhau, chưa mã hóa. Câu hỏi này tính cho toàn bộ dữ liệu |
| Người dùng yêu cầu xóa được không? | Có | Rời bảng xếp hạng hoặc bấm "Xóa dữ liệu" là xóa trên máy chủ. Người đã gỡ game gửi yêu cầu qua trang `xoa-du-lieu.html` (mục 6) |
| Đường dẫn chính sách quyền riêng tư | Địa chỉ trang công khai | Nội dung: `PRIVACY_POLICY.md` |

Kiểm tra lại quyền của file trước mỗi lần tải lên, theo mục 18 của `BUILD_GUIDE.md`.

## 4. Các khai báo khác

| Mục | Trả lời đề xuất | Lý do |
|---|---|---|
| Quảng cáo | Không có | |
| Quyền truy cập ứng dụng | Không cần đăng nhập. Ghi chú cho người duyệt: cần điện thoại có ARCore; vào Luyện tập, chọn Sinh Tồn một mình là chơi được ngay, không cần marker. Lần đầu có hướng dẫn ngắn, bấm Bỏ qua nếu không cần. Marker in kèm chỉ dùng cho các chế độ chơi cùng bạn bè | Người duyệt chỉ có một máy và không có marker vẫn phải thấy được game chạy |
| Đối tượng | Từ 13 tuổi | Chọn nhóm dưới 13 tuổi thì phải theo thêm chính sách dành cho gia đình, và game yêu cầu di chuyển ngoài đời thật |
| Tin tức, sức khỏe, tài chính, cơ quan nhà nước | Không | |

**Phân loại nội dung (IARC).** Trả lời đúng với game hiện tại:

- Có bắn súng vào bia, drone, robot và người chơi khác. Người chơi khác hiện thành hình robot; bị hạ thì biến mất rồi trở lại, không máu, không thương tích.
- Vũ khí là súng laser tưởng tượng.
- Không có nội dung tình dục, ngôn từ tục, chất kích thích, cờ bạc.
- Người chơi tương tác với nhau trong trận qua mạng Wi-Fi chung và thấy tên hiển thị do người khác tự đặt. Không có trò chuyện bằng chữ hay giọng nói.
- Bảng xếp hạng chung chỉ hiện tên do máy chủ đặt, ảnh có sẵn và điểm; người chơi không gửi được chữ cho nhau.
- Không chia sẻ vị trí địa lý, không mua hàng.

## 5. Trước khi bấm gửi

- [ ] Chốt ID ứng dụng. Đã tải lên một lần thì không đổi và không dùng lại được.
- [ ] Tạo trang web với tên và email thật rồi đăng lên (mục 6): chính sách quyền riêng tư, trang xóa dữ liệu, trang tải marker.
- [ ] Điền địa chỉ trang chính sách và trang xóa dữ liệu vào Play Console, thêm địa chỉ trang marker vào mô tả ở mục 1.
- [ ] Hoàn thành phần B của M1 đến M7 trên điện thoại thật.
- [ ] Chụp ảnh màn hình.
- [ ] Tài khoản cá nhân tạo sau 13/11/2023: thử kín với ít nhất 12 người trong 14 ngày liên tục ([nguồn](https://support.google.com/googleplay/android-developer/answer/14151465)).

## 6. Trang web công khai

| Trang | Nội dung lấy từ | Dùng cho |
|---|---|---|
| `quyen-rieng-tu.html` | `PRIVACY_POLICY.md` | Ô chính sách quyền riêng tư trong Play Console |
| `xoa-du-lieu.html` | `Web/xoa-du-lieu.md` | Ô đường dẫn yêu cầu xóa dữ liệu |
| `marker.html` | `Web/marker.md` | Người chơi tải marker, có thêm bản mở trên máy tính xách tay |
| `index.html` | `Web/index.md` | Trang chủ, dẫn tới ba trang trên |

Tạo bản để đăng, chạy trong thư mục project:

```
python Tools/build_web_pages.py --name "Tên trên Google Play" --email "email liên hệ"
```

Kết quả nằm trong `Builds/Web`. Chép cả thư mục lên dịch vụ web tĩnh. Không điền tên và email thì script tạo bản nháp trong `Builds/Web-nhap`. Tên và email chỉ nằm trong trang tạo ra, không lưu vào Git.

Email này hiện công khai, nên dùng một địa chỉ riêng cho game.

**Khi nhận yêu cầu xóa.** Trang đã hẹn xử lý trong 30 ngày. Mở SQL Editor của Neon, nhánh production:

```sql
SELECT p.id, p.avatar, p.created_at, b.mode_id, b.score
FROM players p LEFT JOIN best_scores b ON b.player_id = p.id
WHERE p.display_name = 'Xạ Thủ 4821';
```

Tên có thể trùng: so điểm với email để chọn đúng dòng. Sau đó xóa theo `id`, điểm sẽ tự xóa theo:

```sql
DELETE FROM players WHERE id = 'id vừa tìm được';
```

Trả lời email để báo đã xóa. Trang và chính sách ghi Neon giữ lịch sử 6 giờ; đổi thời gian này trên Neon thì phải sửa cả hai.
