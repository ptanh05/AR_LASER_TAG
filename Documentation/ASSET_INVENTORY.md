# Danh sách asset — AR Laser Tag

Mỗi asset đưa vào project phải có một dòng ở đây trước khi tích hợp: tên, nguồn, giấy phép, nơi dùng.
Cột cuối lấy từ danh sách asset trong log build ngày 26/12/2026. Package của Unity nằm ở `PACKAGE_MANIFEST.md`, không ghi lại ở đây.

---

## Asset đang có trong project

| Asset | Loại | Nguồn | Giấy phép | Dùng ở đâu | Có trong APK |
|---|---|---|---|---|---|
| `Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset` | Font TextMeshPro có đủ chữ tiếng Việt | Tạo từ Be Vietnam Pro Medium bằng `UiKit` | SIL OFL 1.1 | Mọi chữ trừ tiêu đề | Có |
| `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | Font gốc | TMP Essential Resources trong package `com.unity.ugui` 2.0.0 | SIL OFL 1.1, bản giấy phép ở `LiberationSans - OFL.txt` cùng thư mục | Phông dự phòng của TextMeshPro | Có (khoảng 345 KB), do font dự phòng của TextMeshPro tham chiếu |
| `Assets/TextMesh Pro/Resources/`, `Assets/TextMesh Pro/Shaders/` | Cài đặt, material và shader của TextMeshPro | TMP Essential Resources | Unity Companion | Hiển thị chữ | Có |
| `Assets/_Project/Art/Markers/ArenaMarker_A.png`, `ArenaMarker_B.png` | Hai ảnh marker để máy nhận ra | Tự tạo bằng `Tools/generate_markers.py`, không dùng ảnh bên thứ ba | Của project | Căn chỉnh sân (A), kiểm tra sai số (B) | Không, APK chỉ chứa dữ liệu nhận dạng trong thư viện marker |
| `Assets/_Project/Art/UI/UI_MarkerA.png` | Hình marker A thu nhỏ còn 288×400 | Thu nhỏ từ `ArenaMarker_A.png` của project; đổi marker thì phải làm lại | Của project | Chỉ cho người chơi biết cần quét hình nào | Có |
| `Assets/_Project/Art/Markers/ArenaMarkerLibrary.asset` | Thư viện marker cho ARCore | Tạo bằng menu **Tạo thư viện marker** từ hai ảnh trên | Của project | `ARTrackedImageManager` trong scene thử AR | Có (14,8 KB, gồm dữ liệu nhận dạng ARCore tạo lúc build) |
| `Assets/_Project/Art/Arena/` (`TargetBoard`, `FloorRing`, 4 vật liệu `Arena*`) | Vùng trúng đạn của bia, vòng sàn, vật liệu của biên sân, cột và thanh máu | Tự tạo bằng `ArenaArtBuilder` (menu **Dựng lại asset sân**) | Của project | Sân và mục tiêu tập bắn | Có |
| `Assets/_Project/Prefabs/PracticeTarget.prefab` | Mục tiêu tập bắn có collider và thanh máu | Tự tạo bằng `ArenaArtBuilder` | Của project | `ArenaView` trong scene thử AR | Có |
| `Assets/_Project/Art/Arena/ShotGlow.mat`, `ArenaOrange.mat` | Vật liệu tạm của M3 và M4 | Tự tạo | Của project | Không còn dùng, giữ lại chờ quyết định xóa | Không |
| `Documentation/Print/arena-markers-a4.pdf` | Hai trang A4 để in marker | Tự tạo bằng `Tools/generate_markers.py`; chữ trên trang dùng LiberationSans (SIL OFL 1.1) từ `Assets/TextMesh Pro/Fonts/` | Của project | In ra giấy, xem mục 12 của `BUILD_GUIDE.md` | Không |
| `Assets/TutorialInfo/`, `Assets/Readme.asset` | Trang giới thiệu của template | Template URP của Unity | Unity Companion | Không dùng | Chỉ script `Readme.cs` (0,1 KB) |

---

## Việc cần xử lý

Không có.

## Asset đã xoá

- **EmojiOne** (25/12/2026, đã được phê duyệt): bộ ảnh emoji mẫu đi kèm TMP Essential Resources, trò chơi không dùng và giấy phép thương mại không rõ. Đã xoá ảnh, file mô tả, sprite asset và tham chiếu trong `TMP Settings`. Nếu import lại TMP Essential Resources, bộ ảnh này sẽ quay lại và phải xoá lần nữa.

---

## Asset 3D, âm thanh, hiệu ứng (M5)

### Tự tạo

| Asset | Loại | Tạo bằng | Dùng ở đâu | Có trong APK |
|---|---|---|---|---|
| `Assets/_Project/Models/Weapons/SM_Weapon_*.fbx` (6 file) | Mô hình sáu súng, 3.240 đến 5.986 tam giác | `Tools/blender/build_models.py`; file nguồn ở `ArtSource/Blender/` | Prefab trong `Prefabs/Weapons/` | Có |
| `Assets/_Project/Models/Targets/SM_Target_Board.fbx` | Mô hình bia, 3.808 tam giác | Như trên | `PracticeTarget.prefab` | Có |
| `Assets/_Project/Models/Targets/SM_Target_Drone.fbx`, `SM_Target_Boss.fbx` | Mô hình drone (5.680) và boss (11.822 tam giác) | Như trên | `Prefabs/Targets/`, có luật chơi từ M7 | Có |
| `Assets/_Project/Art/Shaders/` | Shader mô hình và shader phát sáng | Viết tay | Mọi mô hình, mọi hiệu ứng | Có |
| `Assets/_Project/Art/Effects/T_FX_Beam.png` | Hình dải sáng của tia laser | Tạo bằng code | Tia laser | Có |
| `Assets/_Project/Art/WeaponIcons/` (6 ảnh) | Biểu tượng súng | Kết xuất từ mô hình bằng `build_models.py` | Đã dùng ở Kho vũ khí, Chọn vũ khí và giao diện bắn | Có |

Giấy phép của các asset trên: của project. Mỗi mô hình có một vật liệu dùng chung và không có texture.

### Tải từ ngoài

Cả hai bộ đều của **Kenney** (kenney.nl), giấy phép **CC0 1.0**: dùng thương mại được, không bắt buộc ghi công. Tải ngày 25/12/2026. Bản giấy phép đi kèm bộ gốc nằm cạnh file.

**Particle Pack** — https://opengameart.org/content/particle-pack-80-sprites

| File trong `Assets/_Project/Art/Effects/` | File gốc | Dùng cho |
|---|---|---|
| `T_FX_Glow.png` | `circle_05` | Quầng sáng, tia lửa, đạn bay |
| `T_FX_Ring.png` | `circle_02` | Vòng nổ |
| `T_FX_Flash.png` | `scorch_01` | Chớp đầu nòng, chớp nổ |
| `T_FX_Electric.png` | `spark_02` | Tia điện của vụ nổ |

**Sci-Fi Sounds 1.0** — https://opengameart.org/content/sci-fi-sounds

Trộn và cắt bằng `Tools/prepare_sfx.py`, kết quả nằm trong `Assets/_Project/Audio/Weapons/`:

| File | File gốc |
|---|---|
| `SFX_Fire_LaserPistol` | `laserSmall_001`, `laserRetro_001` |
| `SFX_Fire_LaserRifle` | `laserSmall_003`, `laserRetro_003` |
| `SFX_Fire_PlasmaGun` | `laserLarge_002`, `laserSmall_002` |
| `SFX_Fire_EnergyCannon` | `laserLarge_001`, `explosionCrunch_000` |
| `SFX_Fire_LaserSniper` | `laserLarge_004`, `laserSmall_001`, `laserRetro_000` |
| `SFX_Fire_DualLasers` | `laserSmall_002`, `laserRetro_001` |
| `SFX_Blast_Plasma` | `explosionCrunch_002`, `forceField_002` |
| `SFX_Blast_Cannon` | `explosionCrunch_002`, `explosionCrunch_003` |
| `SFX_Impact` | `impactMetal_002`, `laserSmall_003` |
| `SFX_TargetHit` | `impactMetal_004`, `laserRetro_002` |
| `SFX_TargetBreak` | `explosionCrunch_002`, `impactMetal_003` |
| `SFX_ReloadStart` | `impactMetal_004`, `doorOpen_001` |
| `SFX_ReloadEnd` | `impactMetal_000`, `laserRetro_004` |
| `SFX_Switch` | `doorOpen_002`, `impactMetal_002` |

Phòng thử `MarkerRoom.prefab` chỉ gồm khối dựng sẵn của Unity, dùng cho test và không vào APK.

---

## Giao diện và nhạc nền (M6)

### Tự tạo

| Asset | Tạo bằng | Dùng ở đâu | Có trong APK |
|---|---|---|---|
| `Assets/_Project/Art/UI/UI_*.png` | `Tools/make_ui_art.py` | Khung, nút, nền menu | Có |
| `Assets/_Project/Art/UI/Avatars/` (8 ảnh) | `Tools/make_ui_art.py` | Ảnh đại diện | Có |
| `Assets/_Project/Localization/vi.txt` | Viết tay | Chữ trên màn hình | Có |

### Tải từ ngoài (26/12/2026)

Bản giấy phép nằm cạnh file.

| Asset trong project | File gốc | Tác giả, nguồn | Giấy phép |
|---|---|---|---|
| `Art/Fonts/BeVietnamPro-Medium.ttf` → `ARLaserTag_Vi.asset` | cùng tên | The Be Vietnam Pro Project Authors, https://github.com/google/fonts/tree/main/ofl/bevietnampro | SIL OFL 1.1 |
| `Art/Fonts/ChakraPetch-Bold.ttf` → `ARLaserTag_Title.asset` | cùng tên | The Chakra Petch Project Authors, https://github.com/google/fonts/tree/main/ofl/chakrapetch | SIL OFL 1.1 |
| `Art/UI/Icons/` | bộ Game Icons, bản trắng 2x | Kenney, https://opengameart.org/content/game-icons | CC0 1.0 |
| `Audio/UI/` | bộ Interface Sounds, xem `Tools/prepare_ui_audio.py` | Kenney, https://opengameart.org/content/interface-sounds | CC0 1.0 |
| `Audio/Music/MUS_Menu.ogg` | Loading screen loop | HaelDB, https://opengameart.org/content/loading-screen-loop | CC0 1.0 |
| `Audio/Music/MUS_Battle.ogg` | Cyber Runner Music, nối đầu cuối để lặp | ansimuz, https://opengameart.org/content/cyber-runner-music | CC0 1.0 |

---

## Mục tiêu và boss (M7)

Không tải thêm gì từ ngoài.

| Asset trong `Assets/_Project/` | Tạo bằng | Giấy phép | Dùng ở đâu | Có trong APK |
|---|---|---|---|---|
| `Models/Targets/SM_Target_Orb.fbx`, `SM_Target_Hologram.fbx`, `SM_Target_BossOrb.fbx` (2.962, 2.296 và 1.832 tam giác) | `Tools/blender/build_models.py`; file nguồn ở `ArtSource/Blender/` | Của project | Mục tiêu nổi, hình chiếu, cầu năng lượng của boss | Có |
| `Prefabs/Survival/` (`Scout`, `Guard`, `Leader`) | Ghép bằng `SurvivalEnemyBuilder` từ mô hình drone, quả cầu và boss ở trên | Của project | Robot của chế độ Sinh Tồn Đồng Đội | Có |
| `Art/Shaders/Hologram.shader`, `Art/Targets/` (2 vật liệu) | Viết tay; vật liệu tạo bằng `TargetArtBuilder` | Của project | Hình chiếu và khiên của boss | Có |
| `Art/UI/UI_Vignette.png` | `Tools/make_ui_art.py` | Của project | Viền đỏ quanh màn hình khi trúng đạn | Có |
| `Art/UI/UI_HitArc.png` | `Tools/make_ui_art.py` | Của project | Vạch cong quanh tâm ngắm, chỉ hướng bị bắn | Có |

Sáu âm thanh trộn thêm từ bộ **Sci-Fi Sounds** của Kenney (CC0 1.0) đã ghi ở phần M5, nằm trong `Audio/Weapons/`:

| File | File gốc |
|---|---|
| `SFX_ShieldHit` | `laserRetro_000`, `impactMetal_001`, `forceField_001` |
| `SFX_BossAlarm` | `laserRetro_004`, `spaceEngineLow_001` |
| `SFX_BossShield` | `laserRetro_003`, `doorClose_001`, `forceField_003` |
| `SFX_BossShot` | `laserLarge_003`, `slime_000` |
| `SFX_BossBreak` | `explosionCrunch_004`, `explosionCrunch_001`, `impactMetal_003` |
| `SFX_PlayerHit` | `laserRetro_002`, `explosionCrunch_002` |

---

## Bản phát hành (M13)

Không tải thêm gì từ ngoài.

| Asset | Tạo bằng | Giấy phép | Dùng ở đâu | Có trong APK |
|---|---|---|---|---|
| `Assets/_Project/Art/AppIcon/` (3 ảnh) | `Tools/make_app_icon.py` | Của project | Biểu tượng ứng dụng | Có |
| `Assets/_Project/Art/UI/Icons/locked.png` | `Tools/make_ui_art.py` | Của project | Nút Quyền riêng tư | Có |
| `Store/icon_512.png`, `Store/feature_1024x500.png` | `Tools/make_app_icon.py` | Của project | Trang Google Play | Không |

---

*Cập nhật lần cuối: M13 phần A (26/12/2026).*
