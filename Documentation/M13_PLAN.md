# M13 — Chuẩn bị bản phát hành

Nhánh: `m13-release`. Developer đã duyệt trước mọi milestone (25/12/2026).

M8 đến M11 cần tài khoản dịch vụ và hai điện thoại, nên phần chuẩn bị phát hành không phụ thuộc vào chúng được làm trước.

## Mục tiêu

- Có APK và AAB bản phát hành, ký được bằng khóa riêng của developer.
- Ứng dụng có biểu tượng riêng, không còn màn hình chờ của Unity.
- Đủ thông tin quyền riêng tư mà Google Play và ARCore yêu cầu, ngay trong ứng dụng.
- Menu chạy 60 khung hình/giây thay vì 30.
- Có số đo tải vẽ và cấp phát bộ nhớ trên máy tính để phát hiện sớm khi có thay đổi làm game nặng lên.

## Phần A: làm được ngay

| Việc | Cách làm |
|---|---|
| Biểu tượng ứng dụng | `Tools/make_app_icon.py` tự vẽ; `ProjectConfigurator` gắn vào Player Settings |
| Màn hình chờ | Tắt logo Unity, nền tối cùng tông với menu |
| Trang "Quyền riêng tư" | Dùng lại trang chữ cuộn của Giấy phép, mở từ Cài đặt và từ cảnh báo an toàn |
| Thông báo ARCore | Nằm trên màn hình cảnh báo an toàn, tức là trước khi camera mở |
| Build phát hành | `AndroidBuilder.BuildReleaseBundle` và `BuildReleaseApk`; khóa ký lấy từ biến môi trường |
| Tốc độ khung hình | `AppBootstrap` đặt 60 cho menu; khi AR chạy, ARSession tự đặt theo camera |
| Số đo | Test PlayMode đọc bộ đếm của Unity giữa ván và so với ngưỡng |
| Tài liệu | Chính sách quyền riêng tư, nội dung trang Google Play, kiến trúc, thiết kế game, thiết kế kỹ thuật, kế hoạch test |

Package cần cài: không. Asset cần tải: không, mọi hình đều tự vẽ.

## Phần B: chờ developer

- Tài khoản Google Play Console (phí 25 USD, trả một lần).
- Khóa ký do developer tạo và giữ.
- ID ứng dụng chính thức. `com.arlasertag.prototype` không đổi được nữa sau lần tải lên đầu tiên.
- Trang web công khai chứa chính sách quyền riêng tư và một email liên hệ.
- Ảnh chụp màn hình trên điện thoại thật.
- Ít nhất 12 người thử trong 14 ngày liên tục, nếu là tài khoản cá nhân tạo sau 13/11/2023.

## Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Mật khẩu khóa ký lọt vào Git | Chỉ đọc từ biến môi trường, khôi phục Player Settings sau khi build |
| Bản phát hành hỏng ở chỗ bản thử không hỏng | Cài bản phát hành lên máy ảo và mở từng màn hình |
| R8 xóa nhầm lớp Java của ARCore | Không bật R8 cho tới khi có điện thoại để kiểm tra |
| Số đo trên máy tính bị hiểu là hiệu năng điện thoại | Ghi rõ nguồn; KPI khung hình chỉ kết luận sau khi đo trên điện thoại |

## Kiểm thử

- EditMode và PlayMode toàn bộ.
- Kiểm tra 16 KB, `zipalign`, quyền và chữ ký của cả APK lẫn AAB.
- Máy ảo: mở ứng dụng, Cài đặt, Quyền riêng tư, cảnh báo an toàn, nút Back.

## Kết quả mong đợi

Khi developer có tài khoản Google Play và khóa ký, chỉ cần đặt bốn biến môi trường, chạy một lệnh và tải file AAB lên.
