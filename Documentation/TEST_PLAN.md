# Kế hoạch kiểm thử — AR Laser Tag

## Bốn tầng

| Tầng | Kiểm tra gì | Chạy khi nào |
|---|---|---|
| EditMode, 804 test | Luật chơi, súng, lọc mẫu marker, lưu dữ liệu, chữ tiếng Việt, ranh giới module | Mỗi lần sửa code |
| PlayMode, 62 test | Cả ứng dụng trong một căn phòng ảo (XR Simulation), bằng thao tác chạm giả lập | Trước mỗi commit |
| Máy ảo Android | APK mở được, menu, liên kết, nút Back, biểu tượng | Trước mỗi bản phát hành |
| Điện thoại thật | AR, cảm giác bắn, FPS, nhiệt, âm thanh, rung | Phần B của mỗi milestone |

Lệnh chạy test nằm ở mục 9 của `CLAUDE.md`; máy ảo ở mục 7.1 của `BUILD_GUIDE.md`.

## Điều các tầng trên máy tính không chứng minh được

- XR Simulation nhận marker hoàn hảo. Nó không cho biết marker giấy có nhận được trong phòng tối hay không.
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
| 8 | Chơi 15 phút liên tục: FPS và nhiệt | M12 |

Từ chối quyền camera cũng phải thử trên điện thoại, vì máy ảo dừng ở bước cài ARCore trước khi hỏi quyền.

## Điều kiện để phát hành thử

- Toàn bộ test EditMode và PlayMode đạt.
- Bản phát hành qua các bước kiểm tra ở mục 18 của `BUILD_GUIDE.md`.
- Các mục 1 đến 7 ở bảng trên đạt trên ít nhất một điện thoại.
- Không còn lỗi làm văng ứng dụng, mất dữ liệu hoặc kẹt ở một màn hình.

## Test hay hỏng ngẫu nhiên

`Calibration_MarkerA…` hỏng một lần ngày 26/12/2026 và đạt ở mọi lần chạy lại. Chưa rõ nguyên nhân. Nếu gặp lại, giữ file kết quả và log trước khi chạy lại.
