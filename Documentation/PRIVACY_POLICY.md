# Chính sách quyền riêng tư của AR Laser Tag

> **Trước khi đăng:** thay `[TÊN NHÀ PHÁT TRIỂN]` và `[EMAIL LIÊN HỆ]` bằng cách chạy `Tools/build_web_pages.py` (mục 6 của `STORE_LISTING.md`), không sửa thẳng vào file này. Trang phải công khai, xem được từ mọi nước, không cần đăng nhập, không dùng file PDF. Phần tiếng Việt phải khớp với `Assets/_Project/Localization/privacy.txt` trong ứng dụng; sửa một bên thì sửa cả bên kia, rồi dựng lại scene bằng `RebuildAll` với `-forceRebuildScene`.

Cập nhật ngày 28/12/2026

Chính sách này áp dụng cho trò chơi AR Laser Tag trên Android, do [TÊN NHÀ PHÁT TRIỂN] phát triển.

## Tóm tắt

Trò chơi không cần đăng ký tài khoản và không có quảng cáo. Chơi một mình thì không cần mạng. Khi bạn chơi cùng người khác, thông tin của phòng và trận đấu chỉ được gửi trong mạng Wi-Fi chung. Trò chơi chỉ dùng internet cho bảng xếp hạng chung: mở bảng là tải bảng về để xem, còn điểm của bạn chỉ được gửi lên sau khi bạn đồng ý tham gia.

## Camera

Trò chơi dùng camera để hiện sân chơi lên khung cảnh thật quanh bạn, theo dõi chuyển động của điện thoại và nhận ra tấm marker đặt gốc sân. Hình ảnh được xử lý ngay trên điện thoại. Trò chơi không chụp, không quay, không lưu và không gửi hình ảnh đi đâu.

Bạn có thể tắt quyền camera trong phần Cài đặt của Android. Khi đó menu vẫn dùng được nhưng không vào sân được.

## Dữ liệu lưu trên điện thoại

Trò chơi lưu tên hiển thị và ảnh đại diện bạn chọn, cài đặt, súng đã chọn, cấp độ, nhiệm vụ trong ngày, điểm và thống kê các ván đã chơi. Dữ liệu này nằm trong vùng lưu trữ riêng của ứng dụng và được giữ cho tới khi bạn xóa.

Nếu bạn bật tính năng sao lưu của Android, hệ điều hành có thể đưa dữ liệu này vào bản sao lưu trong tài khoản Google của bạn. Nhà phát triển không xem được bản sao lưu đó.

## Chơi cùng người khác qua Wi-Fi

Khi bạn tạo hoặc tham gia phòng chơi, máy của bạn gửi cho các máy trong phòng: tên hiển thị, ảnh đại diện (chọn từ bộ hình có sẵn), súng đang mang, vị trí và hướng của điện thoại trong sân chơi, các phát bắn và điểm số. Vị trí này chỉ tính từ tấm marker, không phải vị trí địa lý của bạn.

Máy tạo phòng còn thông báo tên chủ phòng, số người và địa chỉ của máy trong mạng Wi-Fi để máy khác tìm thấy phòng. Bất kỳ ai dùng chung mạng Wi-Fi cũng có thể thấy thông báo này.

Dữ liệu đi thẳng giữa các điện thoại, không qua máy chủ của nhà phát triển, chỉ được giữ trong bộ nhớ khi phòng còn mở và không được mã hóa. Bạn nên đặt tên hiển thị không phải tên thật và chơi trên mạng Wi-Fi mà bạn tin tưởng. Không vào phòng chơi thì không có dữ liệu nào được gửi qua Wi-Fi cho máy khác.

## Bảng xếp hạng chung

Khi bạn mở Bảng xếp hạng, trò chơi tải bảng từ máy chủ của nhà phát triển về để hiển thị. Nếu bạn chưa tham gia, yêu cầu tải không kèm tên, điểm hay mã nào nhận ra bạn.

Trò chơi hỏi trước và chỉ gửi điểm sau khi bạn đồng ý tham gia. Lúc đó trò chơi gửi số thứ tự ảnh đại diện (chọn từ bộ hình có sẵn), kết quả ván cao điểm nhất đã lưu trên máy ở mỗi chế độ tính giờ, và kết quả các ván tính giờ bạn chơi sau đó: chế độ chơi, điểm, số phát bắn, số phát trúng, số mục tiêu hạ được và có hạ boss hay không.

Máy chủ tự đặt cho bạn một tên ngẫu nhiên, ví dụ "Xạ Thủ 4821", và tạo một khóa ngẫu nhiên lưu trên điện thoại để nhận ra bạn ở lần gửi sau. Máy chủ giữ tên này, số ảnh đại diện, điểm cao nhất ở mỗi chế độ, thời điểm và mã của ván gửi gần nhất, cùng bản mã hóa một chiều của khóa. Tên hiển thị trong hồ sơ, mã thiết bị và email của bạn không được gửi đi.

Người chơi khác thấy được tên do máy chủ đặt, ảnh đại diện và điểm cao nhất của bạn. Dữ liệu được mã hóa khi truyền và lưu ở Singapore, trên dịch vụ của công ty Neon. Giống mọi kết nối internet, máy chủ của Neon nhận được địa chỉ IP của bạn, kể cả khi bạn chỉ xem bảng; nhà phát triển không lưu địa chỉ này cùng điểm của bạn.

Dữ liệu được giữ cho tới khi bạn xóa. Tắt "Bảng xếp hạng chung" trong Cài đặt là rời bảng và xóa tên cùng mọi điểm của bạn trên máy chủ. Bản lưu lịch sử của Neon còn chứa dữ liệu đã xóa tối đa 6 giờ rồi tự mất. Nếu lúc đó không có mạng, trò chơi sẽ xóa khi có mạng trở lại và bạn đang mở menu.

## Xóa dữ liệu

Vào Cài đặt trong trò chơi, chọn "Xóa dữ liệu" để xóa toàn bộ dữ liệu trò chơi đã lưu, kể cả tên và điểm trên bảng xếp hạng chung. Gỡ ứng dụng chỉ xóa dữ liệu trên điện thoại, nên hãy tắt Bảng xếp hạng chung trong Cài đặt trước khi gỡ. Nếu đã gỡ, hãy gửi tên của bạn trên bảng và điểm cao nhất tới email liên hệ để được xóa.

## Dịch vụ AR của Google

Ứng dụng này chạy trên [Dịch vụ Google Play cho thực tế tăng cường](https://play.google.com/store/apps/details?id=com.google.ar.core) (Google Play Services for AR, còn gọi là ARCore), do Google cung cấp và tuân theo [Chính sách quyền riêng tư của Google](https://policies.google.com/privacy). Trò chơi không dùng tính năng định vị hay neo đám mây của ARCore.

## Rung

Quyền rung chỉ dùng để báo khi bạn hạ mục tiêu. Bạn có thể tắt trong Cài đặt.

## Trẻ em

Trẻ em cần có người lớn đi kèm và giám sát khi chơi, nên dùng tên hiển thị không phải tên thật, và chỉ tham gia bảng xếp hạng chung khi người lớn đồng ý. Bảng này không hiện tên do người chơi tự gõ.

## Thay đổi

Nếu bản sau gửi thêm loại dữ liệu nào khác, chính sách này sẽ được cập nhật trước khi tính năng đó hoạt động.

## Liên hệ

[TÊN NHÀ PHÁT TRIỂN], email [EMAIL LIÊN HỆ].

---

# AR Laser Tag Privacy Policy

Last updated: 28 December 2026

This policy covers the Android game AR Laser Tag, developed by [TÊN NHÀ PHÁT TRIỂN].

**Summary.** The game needs no sign-up and shows no ads. Playing alone needs no network connection. When you play with others, room and match information is sent only within your shared Wi-Fi network. The game uses the internet only for the shared leaderboard: opening it downloads the board so you can view it, and your scores are sent only after you agree to join.

**Camera.** The camera is used to show the arena over your surroundings, track the phone's movement and recognise the printed marker. Images are processed on the device. The game does not take, record, store or send any images. You can revoke the camera permission in Android settings; the menus still work, but you cannot enter the arena.

**Data stored on your phone.** The game saves your chosen display name and avatar, settings, selected weapons, level, daily missions, scores and match statistics in the app's private storage, and keeps them until you delete them. If Android backup is turned on, the system may include this data in the backup in your own Google account. The developer cannot see that backup.

**Playing with others over Wi-Fi.** When you create or join a room, your phone sends the other phones in that room your display name, avatar (chosen from built-in pictures), selected weapons, the phone's position and direction inside the arena, your shots and your score. This position is measured from the printed marker; it is not your geographic location. The phone that created the room also announces the host's display name, the number of players and its address on the Wi-Fi network so that others can find the room; anyone on the same Wi-Fi network can see this announcement. The data travels directly between phones, does not pass through any developer server, is kept in memory only while the room is open, and is not encrypted. We suggest using a display name that is not your real name and playing on a Wi-Fi network you trust. If you do not enter a room, nothing is sent to other phones.

**Shared leaderboard.** When you open the leaderboard, the game downloads it from the developer's server. If you have not joined, that request contains no name, score or code that identifies you. The game asks first and sends scores only after you agree to join. It then sends your avatar number (chosen from built-in pictures), the result of your best saved match in each timed mode, and the results of timed matches you play afterwards: mode, score, shots fired, shots hit, targets destroyed and whether the boss was defeated. The server gives you a random name, for example "Xạ Thủ 4821", and creates a random key that is stored on your phone so it can recognise you next time. The server keeps that name, the avatar number, your best score in each mode, the time and ID of the last match you sent, and a one-way hash of the key. Your profile display name, device identifiers and email are not sent. Other players can see the server-given name, your avatar and your best scores. The data is encrypted in transit and stored in Singapore on services run by Neon. As with any internet connection, Neon's servers receive your IP address, even if you only view the board; the developer does not store it with your scores. The data is kept until you delete it. Turning off "Bảng xếp hạng chung" (Shared leaderboard) in the settings removes you from the board and deletes your name and all your scores from the server. Neon's change history holds deleted data for up to 6 hours before it expires. If there is no connection at that moment, the game deletes them once a connection is available and you have the menu open.

**Deleting your data.** In the game's settings, choose "Xóa dữ liệu" (Delete data) to erase all saved game data, including your name and scores on the shared leaderboard. Uninstalling the app removes only the data on the phone, so turn off the shared leaderboard in the settings before uninstalling. If you have already uninstalled, email us the name shown for you on the leaderboard and your best score, and we will delete it.

**Google AR service.** This application runs on [Google Play Services for AR](https://play.google.com/store/apps/details?id=com.google.ar.core) (ARCore), which is provided by Google and governed by the [Google Privacy Policy](https://policies.google.com/privacy). The game does not use ARCore geospatial features or Cloud Anchors.

**Vibration.** Used only to signal hits. It can be turned off in the settings.

**Children.** Children should play with an adult present, use a display name that is not their real name, and join the shared leaderboard only if an adult agrees. The leaderboard never shows names typed by players.

**Changes.** If a later version sends any other kind of data, this policy will be updated before that feature goes live.

**Contact.** [TÊN NHÀ PHÁT TRIỂN], email [EMAIL LIÊN HỆ].
