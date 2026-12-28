# Thiết kế kỹ thuật — AR Laser Tag

Giải thích các quyết định khó thấy khi chỉ đọc code. Cách chia module nằm ở `ARCHITECTURE.md`.

## Tự đặt sân khi chơi một mình

`AutoArenaPlacer` gọi `PlaceAroundPlayer` ngay khi máy theo dõi tốt. Hàm này không chờ thấy sàn: nếu đã có mặt phẳng dưới chân thì dùng nó, chưa có thì coi sàn thấp hơn máy 1,4 m. Đoán lệch vài chục xăng-ti-mét chỉ làm mục tiêu cao hoặc thấp hơn chừng đó, còn bắt chờ thì phiền hơn nhiều.

Mỗi ván đặt lại một lần, vì người chơi có thể đã đi chỗ khác. Sân đã tự chọn bằng Chỉnh sân hoặc marker thì được giữ (`ArenaSetupFlow.Automatic` là false).

Sân tự đặt không vẽ biên và không cảnh báo: người chơi chưa hề xem khoảng trống đó có vừa phòng không, nên cảnh báo sẽ sai chỗ.

## Đặt gốc sân trên sàn bằng tay

`ArPlaneDetector.TryGetFloor` tìm mặt phẳng ngang thấp nhất gần chỗ camera đang nhìn, thấp hơn camera ít nhất 0,8 m để không nhầm mặt bàn. Gốc sân nằm sau lưng người chơi 0,75 m, nên vừa đặt xong không bị báo sát biên. Máy yếu chỉ nhận ra từng mảng sàn nhỏ, nên một mảng cách chỗ nhìn không quá 1 m là đủ.

Gốc này chỉ có nghĩa trên một máy. Vào phòng nhiều người thì nó bị bỏ và mọi máy phải quét marker A.

Quét mặt phẳng chỉ bật ở màn hình căn chỉnh và lúc chờ tự đặt sân. Nhận diện ảnh chỉ bật khi đang tìm hoặc lấy mẫu marker. AR Foundation giữ vị trí marker cũ khi tắt nhận diện, nên `ARMarkerTracker` chỉ tin ảnh đã được cập nhật kể từ lần bật gần nhất.

## Đặt gốc sân bằng marker

1. ARCore báo vị trí marker A liên tục, nhưng từng lần đọc bị rung. `ArenaCalibration` gom 30 mẫu, mỗi 0,1 giây một mẫu.
2. Mẫu chỉ được nhận khi máy cách marker 0,25 đến 1,5 m và nghiêng không quá 45°.
3. Cần ít nhất 15 mẫu tốt, dao động không quá 2 cm và 1,5°. Không đạt thì báo lý do và cho quét lại.
4. Gốc sân gắn vào một anchor, nên đi theo khi ARCore chỉnh lại bản đồ.

Các ngưỡng nằm trong `CalibrationSettings`. Đây là số tính trước, phải chỉnh lại sau khi đo trên điện thoại thật.

Mất theo dõi quá 0,3 giây thì game dừng bắn và dừng đồng hồ. Có lại đủ 0,5 giây thì chơi tiếp, và game đề nghị kiểm tra lại gốc sân.

## Bắn

- **Tia tức thời:** raycast từ giữa màn hình, tức là từ camera AR. Hiệu ứng vẽ từ nòng súng, nhưng việc trúng hay không chỉ tính theo tia này.
- **Đạn bay:** kiểm tra cả đoạn đường đạn đi trong khung hình, nên đạn nhanh không xuyên qua mục tiêu mỏng. Vụ nổ giảm dần sát thương từ tâm ra rìa, ở rìa còn 30%.

`WeaponState` là C# thuần: tốc độ bắn, băng đạn và nạp đạn test được mà không cần scene.

## Luật chơi

`PracticeMatch` (thời gian, điểm, chuỗi) và `BossBrain` (lộ thân, khiên, nhịp bắn) cũng là C# thuần và nhận thời gian qua `Tick(deltaTime)`. `MatchController` nối chúng với súng và mục tiêu, và là nơi duy nhất đổi `Time.timeScale`.

## Sinh Tồn một mình — đồng hồ riêng và luật nối lại

**Đồng hồ riêng.** Luật chơi chỉ tiến khi `SoloSurvival` gọi `SoloSession.Tick(dt)`, nên lúc tạm dừng, mất tracking hoặc đang chỉnh sân thì robot, đạn và đồng hồ đều đứng yên. `Time.timeScale` cũng về 0 khi tạm dừng để hiệu ứng và hoạt ảnh dừng theo. Khi chơi tiếp, `SoloSurvival.IsHeld` giữ `timeScale = 0` thêm 3 giây và đếm bằng thời gian thực; `Suspend` và `Dispose` luôn trả `timeScale` về 1.

**Qua luật nối lại.** Vị trí robot và đạn tính theo gốc sân, nên khi sân được đặt lại chúng đi theo sân mới. `SoloSession.Rejoin(arena)` đổi kích thước sân (`RoomServer.ReplaceArena`) rồi vào lại phòng bằng đúng mã người chơi cũ, tức là dùng luật nối lại của trận nhiều người: được che chắn vài giây, quên vị trí cũ và nạp đầy súng. Đạn robot đang bay vẫn còn và không bị gửi lặp, vì máy chủ trong máy không chạy trong lúc chỉnh sân.

## Lưu dữ liệu

Một file JSON trong thư mục riêng của ứng dụng. `SaveStore` (qua `SafeFile`) ghi ra file tạm rồi mới thay file cũ, nên tắt máy giữa chừng không làm mất dữ liệu. File đọc không được thì đổi tên thành `.corrupt` và game báo cho người chơi.

Điểm cao lưu trên máy và người chơi sửa được. Chấp nhận được khi chơi một mình. Trận luyện tập chạy hẳn trên máy, nên bảng xếp hạng chung (M10) chỉ loại được điểm vượt giới hạn của luật chơi và không trao thưởng.

Khóa bảng xếp hạng và các điểm chờ gửi nằm ở file riêng `online.json`, trong thư mục Android không sao lưu, để khóa không đi theo bản sao lưu sang máy khác. `LeaderboardClient` chỉ gửi khi đang ở menu, mỗi lúc một yêu cầu, và chờ lâu dần sau mỗi lần lỗi.

Xem bảng không cần tham gia: `LoadBoard` gửi yêu cầu không kèm khóa. Chỉ sau khi người chơi đồng ý thì game mới tạo người chơi trên máy chủ và gửi điểm cao nhất đã lưu của từng chế độ tính giờ. Game tự hỏi đúng một lần, sau ván tính giờ đầu tiên có điểm (`PlayerOptions.onlineAsked`).

## Hiệu năng

- Đạn là dữ liệu trong một danh sách, không phải GameObject. Tia, đạn và hiệu ứng vẽ bằng vài ParticleSystem tạo sẵn, nên bắn không tạo hay hủy đối tượng nào.
- Mô hình không có texture: màu và bóng nằm trong đỉnh, nên các súng dùng chung vật liệu.
- Menu chạy 60 khung hình/giây. Khi AR chạy, tốc độ đi theo camera.

Đo trong Editor ngày 26/12/2026 bằng `PerformanceTests`. **Đây không phải hiệu năng điện thoại:**

| Cảnh | Draw call | SetPass | Tam giác |
|---|---|---|---|
| Sân, đang chờ | 39 | 16 | 22.654 |
| Đang bắn mục tiêu | 38 | 18 | 14.974 |
| Có boss | 32 | 14 | 18.102 |

Script cấp phát 0 byte mỗi khung hình ở mức trung vị; khung hình cao nhất 672 byte. Test sẽ hỏng nếu các số này vượt ngưỡng.

## Build Android

- IL2CPP, ARM64, Android 10 trở lên, Vulkan rồi tới OpenGL ES 3.
- R8 chưa bật, vì nó có thể xóa nhầm lớp Java của ARCore và chưa có điện thoại để kiểm tra.
- `NetworkManifest` khai báo quyền `INTERNET` và `CHANGE_WIFI_MULTICAST_STATE` cho chơi qua Wi-Fi. Khi nâng targetSdk lên 37 phải xin thêm `ACCESS_LOCAL_NETWORK` lúc chạy ([nguồn](https://developer.android.com/privacy-and-security/local-network-permission)). Đổi dữ liệu gửi qua mạng thì sửa cả `privacy.txt`, `PRIVACY_POLICY.md` và mục 3 của `STORE_LISTING.md`.
- Khóa ký đọc từ biến môi trường. Player Settings được trả lại như cũ sau khi build.

## Chơi nhiều người

**Chủ phòng quyết định.** Máy khách gửi vị trí và ý định bắn. `RoomServer` kiểm tra tốc độ bắn, băng đạn và vị trí súng, tua lại vị trí mọi người về lúc người bắn nhìn thấy (tối đa 0,35 giây) rồi mới tính trúng. Người làm chủ phòng vẫn có thể gian lận bằng bản game bị sửa, nên kết quả không được dùng cho bảng xếp hạng.

**Vị trí.** Mỗi máy gửi 30 lần mỗi giây theo tọa độ sân. Máy nhận vẽ chậm hơn 0,12 giây để có hai mốc mà nối cho mượt.

**Gốc sân lệch nhau.** Thân người trong mắt chủ phòng là ống bán kính 0,3 m (`BodyRadiusMeters`). Hai máy căn marker lệch nhau quá mức đó thì ngắm đúng vẫn trượt. Số này đặt trước khi có số đo thật, phải chỉnh lại sau phần B.

**Lỗi của Unity Transport 2.7.5.** Nếu gói chấp nhận kết nối bị mất hoặc tới sau gói kế tiếp, máy khách kẹt mãi ở "đang kết nối" và không có thông báo nào. Trong thử nghiệm 90 lần vào phòng qua mạng xấu giả lập, 25 lần bị kẹt. `NetSession` tự bỏ lần đang kẹt và nối lại sau mỗi 2 giây; chạy lại 90 lần thì không còn lần nào kẹt. Nâng phiên bản gói mạng thì chạy lại `NetSessionTests` trước khi bỏ đoạn này.

**Robot Sinh Tồn.** `SurvivalDirector` chạy ở máy chủ phòng, quyết định đợt, đường bay, phát bắn và sát thương; các máy khác chỉ vẽ lại. Vị trí robot được gửi đều như vị trí người. Cầu năng lượng chỉ gửi một lần lúc bắn ra và một lần lúc vỡ, giữa hai lần đó mỗi máy tự tính theo giờ chung của phòng.

**Cấp phát bộ nhớ.** Mỗi lần gửi, Netcode cấp phát khoảng 41 byte. Vì vậy một gói cho nhiều người được gửi bằng một lần gọi. Không gói nào được gửi cho chính máy chủ phòng qua mạng.

**Gói tin lạ.** Mọi gói đều được kiểm tra độ dài và giá trị trước khi dùng; gói hỏng bị bỏ qua. Dữ liệu không được mã hóa. Game chỉ nối tới địa chỉ trong mạng nội bộ.
