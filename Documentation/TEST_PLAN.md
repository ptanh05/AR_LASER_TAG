# Kế hoạch kiểm thử — AR Laser Tag

## Bốn tầng

| Tầng | Kiểm tra gì | Chạy khi nào |
|---|---|---|
| EditMode, 1017 test | Luật chơi, súng, lọc mẫu marker, lưu dữ liệu, chữ tiếng Việt, ranh giới module | Mỗi lần sửa code |
| PlayMode, 123 test | Cả ứng dụng trong một căn phòng ảo (XR Simulation), bằng thao tác chạm giả lập | Trước mỗi commit |
| Máy ảo Android | APK mở được, menu, liên kết, nút Back, biểu tượng, vào phòng và mở phòng với máy tính | Trước mỗi bản phát hành |
| Điện thoại thật | AR, cảm giác bắn, FPS, nhiệt, âm thanh, rung | Phần B của mỗi milestone |

Lệnh chạy test nằm ở mục 9 của `CLAUDE.md`; máy ảo ở mục 7.1 của `BUILD_GUIDE.md`.

## Trận giữa nhiều tiến trình

`MultiProcessTests` cho nhiều bản game riêng chơi chung một trận trên một máy tính. Test này không chạy cùng bộ PlayMode, phải gọi đích danh. Mỗi tiến trình cần một bản sao của project (một project chỉ mở được trong một Unity), rồi chạy cùng lúc với `-testFilter ARLaserTag.Tests.PlayMode.MultiProcessTests` và các biến môi trường:

| Biến | Giá trị |
|---|---|
| `ARLT_VERSUS_INDEX` | 0 cho chủ phòng, rồi 1, 2, 3 |
| `ARLT_VERSUS_COUNT` | Số tiến trình |
| `ARLT_VERSUS_PORT` | Một cổng UDP trống, giống nhau ở mọi tiến trình |
| `ARLT_VERSUS_FOLDER` | Một thư mục trống dùng chung, tạo mới cho mỗi lần chạy |
| `ARLT_VERSUS_MODE` | `FreeForAll` (mặc định), `Teams` hoặc `Survival`, giống nhau ở mọi tiến trình |

Mỗi tiến trình đặt marker ở vị trí và hướng khác nhau, nên có hệ tọa độ AR riêng như điện thoại thật.

## Bấm lung tung để tìm lỗi

`MonkeyTests` điều khiển cả ứng dụng một cách ngẫu nhiên: chạm mọi nút (kể cả chạm liền mấy cái), gõ chữ lạ, bấm Back, rời ứng dụng rồi quay lại, mất định vị, máy chủ lỗi hoặc chậm, người khác ra vào phòng. Sau mỗi việc, test kiểm tra không có lỗi trong nhật ký, game không đứng yên và luôn có gì đó để bấm. Cuối cùng người chơi phải về được trang chủ, còn hồ sơ và vào được ván mới.

Có hai kiểu:

- `RandomPlay_NeverBreaksTheGame` bắt đầu từ trang chủ, đi khắp các menu và chế độ chơi một mình.
- `RandomPlay_InRoomMatch_NeverBreaksTheGame` vào hẳn một trận nhiều người rồi mới bấm, với Wi-Fi giả lập lúc trễ, lúc mất gói, lúc đứt. Sáu hạt giống liền nhau đi hết ba chế độ ở cả hai vai chủ phòng và khách.

Test này mất nhiều phút nên không chạy cùng bộ PlayMode, phải gọi đích danh, ví dụ `-testFilter "MonkeyTests.*RandomPlay_InRoomMatch"`:

| Biến | Giá trị |
|---|---|
| `ARLT_MONKEY_SEEDS` | Các hạt giống, ví dụ `1-5`. Hạt chẵn chơi ở 25 FPS, hạt chia hết cho 3 là người mới cài game |
| `ARLT_MONKEY_SECONDS` | Số giây của mỗi hạt giống, mặc định 60 |

Trên máy ảo Android dùng công cụ `monkey` có sẵn của Android để thử phần XR Simulation không có: bàn phím, thông báo, ra vào ứng dụng thật. Phải chặn mạng của máy ảo trước, nếu không các lần bấm có thể gửi điểm lên bảng xếp hạng thật:

```
adb -s emulator-5554 shell settings put global private_dns_mode hostname
adb -s emulator-5554 shell settings put global private_dns_specifier khong-co.invalid
adb -s emulator-5554 shell monkey -p com.arlasertag.prototype -s 1 --throttle 60 3000
adb -s emulator-5554 shell dumpsys meminfo com.arlasertag.prototype
```

Khi hỏng, test in ra những việc vừa làm trước lúc lỗi. Mỗi lỗi thật tìm được phải có một test riêng, vì cùng một hạt giống không chắc lặp lại đúng thứ tự khung hình.

## Điều các tầng trên máy tính không chứng minh được

- XR Simulation nhận marker hoàn hảo. Nó không cho biết marker giấy có nhận được trong phòng tối hay không.
- Mạng trong máy tính không mất gói và gần như không trễ. Wi-Fi xấu chỉ được giả lập.
- Máy ảo không chạy được ARCore, nên chưa ai thấy phần AR chạy trên Android.
- Số draw call và tam giác đo trong Editor chỉ để phát hiện khi game nặng lên. KPI 60 và 30 FPS chỉ kết luận từ điện thoại.

## Việc phải làm trên điện thoại

Theo thứ tự này, vì mục sau dựa vào mục trước. Bảng ghi kết quả có sẵn trong `BUILD_GUIDE.md`.

| Thứ tự | Nội dung | Mục |
|---|---|---|
| 1 | Camera, theo dõi, quyền, chạy nền | 9 |
| 2 | Sai số marker đo bằng thước, tối thiểu 5 m | 12 |
| 3 | Mục tiêu đứng yên khi đi quanh, độ trôi | 13 |
| 4 | Ngắm, độ trễ, đạn bay | 14 |
| 5 | Súng, hiệu ứng, độ trễ âm thanh | 15 |
| 6 | Giao diện, nhạc, rung | 16 |
| 7 | Độ khó và an toàn khi có boss | 17 |
| 8 | Hai điện thoại trở lên: sai lệch vị trí, độ trễ, nối lại | Phần B của `M8_PLAN.md` |
| 9 | Chơi 15 phút liên tục: FPS và nhiệt | M12 |

Từ chối quyền camera cũng phải thử trên điện thoại, vì máy ảo dừng ở bước cài ARCore trước khi hỏi quyền.

Lỗi bàn phím trong mục "Lỗi đã biết" của `CHANGELOG.md` cũng phải thử trên cả hai điện thoại:

1. Vào Hồ sơ, chạm ô tên rồi bấm nút Home ngay lập tức, mở lại game. Làm 10 lần. Dễ trúng hơn nếu gửi cả hai thao tác qua cáp: `adb shell "input tap <x> <y>; input keyevent HOME"`.
2. Xem nhật ký có dòng `called recursively` không: `adb logcat -d -s Unity:E`.
3. Để game ở trang chủ 5 phút, so `adb shell dumpsys meminfo com.arlasertag.prototype` trước và sau. Bộ nhớ đứng yên là không bị.
4. Ghi lại máy dùng Vulkan hay OpenGL ES: `adb shell dumpsys gpu --gpustats-app`.

Nếu điện thoại cũng bị, cách thử đầu tiên là đổi Application Entry Point từ `GameActivity` sang `Activity` (mục 11 của `BUILD_GUIDE.md`), rồi phải thử lại toàn bộ phần AR.

## Sinh Tồn một mình — kiểm thử trên điện thoại thật

Chế độ chạy không cần marker hay Wi-Fi; kiểm thử chỉ cần một điện thoại có ARCore. Thực hiện sau mục 7 trong bảng trên.

| Bước | Nội dung | Trạng thái |
|---|---|---|
| ST-1 | Từ Luyện tập, bấm Sinh Tồn một mình → ván bắt đầu không có bước đặt sân | ĐẠT 27/12/2026, J5 Pro: sân tự đặt ngay khi bắt được không gian |
| ST-2 | Đứng yên tại chỗ: robot chỉ xuất hiện phía trước, không ở sau lưng | CHƯA THỬ |
| ST-3 | Vượt đợt 1 (2 robot) → nghỉ 7 giây → đợt 2 có 3 robot | ĐẠT 27/12/2026, J5 Pro: đợt 2 có 3 robot, đếm ngược nghỉ từ 7 giây |
| ST-4 | Bị bắn mất máu rồi vượt đợt → máu tăng thêm 20, không quá 100 | ĐẠT MỘT PHẦN 27/12/2026, J5 Pro: 60 → 80 sau đợt 3; chưa thử mức trần 100 |
| ST-5 | Tạm dừng → chơi tiếp → đếm ngược 3 giây rõ ràng | CHƯA THỬ |
| ST-6 | Hết máu → màn hình kết quả hiện số đợt đã qua | ĐẠT 27/12/2026, J5 Pro: hiện "Bạn đã gục", 3 đợt, 9 hạ, 85%, 0:56 |
| ST-7 | Kỷ lục được lưu; chơi lại với số đợt thấp hơn không ghi đè | ĐẠT MỘT PHẦN 27/12/2026, J5 Pro: kỷ lục 3 đợt được lưu và còn nguyên sau ván bằng điểm; chưa thử ván thấp hơn |
| ST-8 | FPS và nhiệt tương đương Luyện tập tính giờ ở cùng điện thoại | ĐẠT MỘT PHẦN 27/12/2026, J5 Pro: 29,8–30,2 FPS trong ván 56 giây, khung chậm nhất 67 ms; chưa so nhiệt ở ván dài |
| ST-9 | Ở menu 65 giây không có ván: camera tắt (kiểm tra bằng `adb shell dumpsys media.camera`), màn hình tự tối theo cài đặt máy; bấm Home rồi mở lại game thì camera vẫn tắt; chọn chế độ → AR thức, ván bắt đầu bình thường | CHƯA THỬ |
| ST-10 | Máy không hỗ trợ AR và thiếu con quay (Galaxy A04s): vào ván → báo "Điện thoại này không hỗ trợ AR nên không vào trận được", không mở CH Play, không có nút Thử lại | CHƯA THỬ |
| ST-11 | Đợt 4: 2 robot thường ra trước, Chỉ Huy ra sau cùng; bắn vỡ cầu năng lượng thì máu tăng 10; chơi 2 ván, ghi số đợt và thời gian (mong đợi 5–8 đợt, khoảng 2–3 phút) | CHƯA THỬ |
| ST-12 | Cài mới (hoặc xóa dữ liệu game), qua màn hình chào → hướng dẫn hiện ngay. Làm theo từng câu tới hết: dưới 1 phút, đọc kịp, mũi tên chỉ đúng nút BẮN và nút nạp; xong thì về trang chủ, bấm CHƠI NGAY vào thẳng ván thật | CHƯA THỬ |
| ST-13 | Cài đặt → Xem lại hướng dẫn → Bỏ qua → về trang chủ; chơi tiếp thì không hiện hướng dẫn nữa | CHƯA THỬ |
| ST-14 | Chơi hết một ván → màn hình kết quả hiện "+… kinh nghiệm" và thanh cấp; về trang chủ thấy thanh cấp và ba nhiệm vụ đổi theo. Bỏ ván giữa chừng → không đổi. Tắt game mở lại → còn nguyên | CHƯA THỬ |
| ST-15 | Cài mới (hoặc xóa dữ liệu game rồi mở lại): màn hình chào hiện sau màn hình mở đầu. Chạm ô tên → ô nằm trên bàn phím, gõ được tiếng Việt có dấu; bấm Back chỉ đóng bàn phím, chữ còn nguyên và giao diện về chỗ cũ. Chọn ảnh, bấm Bắt đầu → trang chủ và Hồ sơ hiện đúng tên, ảnh. Tắt game mở lại → không hỏi nữa. Cài đè lên bản đã chơi → không hiện màn hình chào | CHƯA THỬ |

## Bảng xếp hạng chung — kiểm thử trên điện thoại thật

Cần mạng internet. Trước khi bấm Tham gia thì không có điểm nào được gửi.

| Bước | Nội dung | Trạng thái |
|---|---|---|
| BX-1 | Chưa tham gia, mở Bảng xếp hạng → thẻ **Mọi người** hiện sẵn bảng và nút **Tham gia** | CHƯA THỬ |
| BX-2 | Chơi xong một ván tính giờ có điểm → vài giây sau game hỏi có tham gia không. Bấm Hủy → không tự hỏi lại ở các ván sau | CHƯA THỬ |
| BX-3 | Bấm Tham gia → điểm cao đã có trên máy lên bảng mà không phải chơi lại; dòng của mình được tô nổi | CHƯA THỬ |
| BX-4 | Chơi thêm một ván tính giờ → màn hình kết quả báo "Hạng … trong tất cả người chơi" | CHƯA THỬ |
| BX-5 | Hai điện thoại cùng tham gia → máy này thấy tên và điểm của máy kia, hạng khớp nhau | CHƯA THỬ |
| BX-6 | Tắt mạng rồi chơi một ván → báo điểm đang chờ gửi; bật mạng lại, về trang chủ → điểm tự lên bảng | CHƯA THỬ |
| BX-7 | Tắt Bảng xếp hạng chung trong Cài đặt → tên và điểm biến mất trên bảng của máy kia | CHƯA THỬ |

## Điều kiện để phát hành thử

- Toàn bộ test EditMode và PlayMode đạt.
- Bản phát hành qua các bước kiểm tra ở mục 18 của `BUILD_GUIDE.md`.
- Các mục 1 đến 7 ở bảng trên đạt trên ít nhất một điện thoại.
- Không còn lỗi làm văng ứng dụng, mất dữ liệu hoặc kẹt ở một màn hình.

## Test hay hỏng ngẫu nhiên

`Calibration_MarkerA…` hỏng một lần ngày 26/12/2026 và đạt ở mọi lần chạy lại. Chưa rõ nguyên nhân. Nếu gặp lại, giữ file kết quả và log trước khi chạy lại.
