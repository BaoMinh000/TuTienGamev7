# Thiên Hải Tu Tiên – Hướng dẫn sử dụng & tùy biến (v1.1 hoàn chỉnh)

Game tu tiên 3D low-poly cho mobile/PC viết bằng Unity. Tài liệu này gồm: cài đặt, **giải thích từng mục trong menu `Tu Tien`**, cách **thêm/chọn model nhân vật (Nam / Nữ / Khác)**, cách **tùy biến mọi thứ**, **cách chơi**, xử lý sự cố và danh sách thay đổi.

> Bản này là **v1.1 đã tích hợp các ưu điểm của bản vá v1.2** (xem mục 9). Dự án dùng đồ họa tạm (capsule/cube) ở những chỗ chưa có model, sẵn sàng thay art.

## Yêu cầu
- Unity **6 (6000.6.12f1)**; tương thích 2022.3 LTS trở lên. Pipeline Built-in hoặc URP đều chạy. Input Handling: **Input Manager (cũ)**.
- Pack **Kevin Iglesias – Human Animations** trong `Assets/Kevin Iglesias`. Kiểm tra điều khoản của pack trước khi đưa lên repo công khai hoặc phát hành.

---------------------------------------------------------------------

## 1. Chạy nhanh (3 bước)

1. Unity Hub → **Add** → chọn thư mục `TuTienGame`. Lần đầu mở, công cụ tự dựng Animator nam/nữ và danh mục nhân vật nếu còn thiếu (không ghi đè gì đã có).
2. Menu **Tu Tien → 0. Setup All** (an toàn: chỉ tạo phần còn thiếu, có hộp thoại tóm tắt kết quả).
3. Mở `Assets/_Project/Scenes/Prototype_Scene` → nhấn **Play** → màn hình **Tạo nhân vật** xuất hiện.

> Bỏ qua bước 2 vẫn chơi được: chỉ cần một scene có 1 GameObject gắn `WorldBootstrap`, dữ liệu mặc định được dựng trong bộ nhớ (`DefaultGameData`).

---------------------------------------------------------------------

## 2. Menu `Tu Tien` – từng mục dùng để làm gì

| Mục menu | Công dụng | Khi nào dùng | Có ghi đè không? |
|---|---|---|---|
| **0. Setup All (an toàn - chỉ tạo phần còn thiếu)** | Lần lượt: material nền → dữ liệu → Animator nam/nữ → danh mục nhân vật → scene. Chỉ tạo cái nào chưa có; cuối cùng hiện hộp thoại tóm tắt đã làm gì. | Lần đầu mở project, hoặc sau khi thêm model/asset. | **Không.** Dữ liệu, Animator, danh mục và scene đã có được giữ nguyên. |
| **1. Tạo Material nền** | Tạo `Resources/Materials/TuTien_Base.mat` đúng shader của pipeline hiện tại (Standard hoặc URP Lit). Game dùng nó vẽ hình khối tạm, nhãn, hiệu ứng. | Khi vật thể màu hồng (magenta), hoặc sau khi đổi Built-in ↔ URP: xóa `TuTien_Base.mat` rồi chạy lại mục này. | Chỉ tạo nếu chưa có. |
| **2. Tạo lại dữ liệu ScriptableObject (GHI ĐÈ)** | Dựng lại toàn bộ dữ liệu mặc định (cảnh giới, linh căn, skill, vật phẩm, linh thú, môn phái, vùng, công pháp) thành asset trong `ScriptableObjects/` và `Resources/GameDatabase.asset`. | Khi muốn **trả mọi số liệu về mặc định**, hoặc sau khi sửa `DefaultGameData.cs` (thêm item, đổi bảng số) và muốn áp dụng. | **Có**: xóa mọi chỉnh sửa trong ScriptableObjects. Có hộp thoại xác nhận. |
| **3. Dựng lại Prototype Scene (GHI ĐÈ)** | Tạo scene mới gồm camera, ánh sáng, mặt đất và object `WorldBootstrap`, đưa vào Build Settings. | Khi scene hỏng hoặc muốn làm lại từ đầu. | **Có**: mất mọi thiết lập trong scene (prefab đã kéo vào WorldBootstrap…). Có hộp thoại xác nhận. |
| **4. Dựng lại Animator nhân vật (GHI ĐÈ)** | Dựng lại `Resources/Animators/TuTien_Human_M` và `_F` từ pack Kevin Iglesias (đi bộ/chạy, nhảy, đánh, niệm chú, trúng đòn, chết…). | Khi lỡ sửa hỏng controller hoặc vừa thêm clip ngồi thiền mới (xem mục 4). | **Có**: xóa chỉnh sửa tay trong 2 controller. Có hộp thoại xác nhận. (Mục 0 chỉ dựng controller **còn thiếu**.) |
| **5. Cập nhật danh mục nhân vật (quét model)** | Tạo/cập nhật `Resources/CharacterCatalog.asset`, tự quét `Prefabs/Player` (người chơi) và `Prefabs/NPC` (NPC), đoán giới tính theo tên (`HumanF`/`female`/`_F` → Nữ, còn lại → Nam). | Lần đầu, và mỗi khi bỏ thêm model vào các thư mục trên. Hoặc tự thêm trong Inspector (mục 3). | Không xóa, không sửa mục đã có; chỉ **thêm** model chưa có. |
| **Mở thư mục save** | Mở thư mục chứa file save (`save.json` và các bản backup xoay vòng). | Khi muốn xóa/copy save, hoặc gửi file để báo lỗi. | – |
| **Cấu hình Android (Player Settings)** | Đặt tên công ty/sản phẩm, package id, hướng ngang, IL2CPP, ARM64, minSdk 26. | Trước khi build Android. | Ghi đè các thiết lập Player Settings tương ứng. |

Ngoài menu: **Window → General → Test Runner → EditMode** để chạy unit test (công thức sát thương, ngũ hành, danh mục nhân vật, save…). Nên chạy sau mỗi lần sửa số liệu.

---------------------------------------------------------------------

## 3. Nhân vật: tạo mới, nhiều model, giới tính

### Màn hình Tạo nhân vật
Khi **chơi mới** (hoặc save cũ chưa chọn nhân vật), game tạm dừng và mở màn *Tạo nhân vật*:

- **Đạo hiệu**: tên nhân vật (tối đa 16 ký tự).
- **Giới tính**: **Nam / Nữ**, và **Khác** (nút này chỉ hiện khi danh mục có ít nhất một model đặt giới tính *Khác*).
- **Ngoại hình**: danh sách model theo giới tính, bấm để xem ngay trên nhân vật (có mô tả nếu bạn điền).
- **Linh căn**: hiện tên, độ hiếm, mô tả và hệ số tu luyện. Có thể **Tung lại linh căn tối đa 3 lần** (nút hiện số lần còn lại). Mỗi lần tung đổi chỉ số, hồi đầy máu, đổi màu vòng hào quang và bộ kỹ năng theo hệ mới.
- **Xoay**: thanh trượt 0–360° hoặc bật **Tự xoay** để ngắm model từ mọi phía.
- **BẮT ĐẦU TU TIÊN** để xác nhận. Tên, giới tính, model và linh căn đã chọn được lưu vào file save.

Quy tắc tung lại linh căn: chỉ khi **tạo nhân vật lần đầu** và nhân vật còn "nguyên sơ" (chưa tu luyện, chưa luân hồi). Về sau, ở **Túi đồ (I) → Đổi nhân vật / giới tính** bạn đổi được tên, giới tính, ngoại hình nhưng **không đổi được linh căn**.

### Bỏ qua màn tạo nhân vật
Chọn object `WorldBootstrap` trong scene, bỏ tick **Show Character Creation**: game dùng model đầu tiên đúng giới tính Nam của danh mục và bắt đầu ngay (vẫn đổi được ở Túi đồ).

### Danh mục nhân vật (`Resources/CharacterCatalog.asset`)
Mỗi dòng trong **Entries** là một ngoại hình:

| Trường | Ý nghĩa |
|---|---|
| `Id` | Mã duy nhất, ghi vào save. **Đừng đổi sau khi đã phát hành.** |
| `Display Name` | Tên hiện ở màn tạo nhân vật. |
| `Gender` | `Nam`, `Nu` hoặc `Khac`. Model `Khac` dùng được cho **mọi** giới tính; chọn giới tính *Khác* thì hiện **tất cả** model. |
| `Prefab` | Prefab hoặc FBX. Nên là **Humanoid** để dùng chung animation có sẵn. |
| `Description` | Mô tả ngắn ở màn tạo nhân vật. |
| `Playable` | Người chơi chọn được. |
| `Npc` | Dùng làm ngoại hình NPC. |
| `Target Height` | Chiều cao mong muốn (mét); game tự co giãn model về cỡ này. `0` = giữ nguyên. |
| `Yaw Offset` | Xoay thêm nếu model quay sai hướng. |
| `Animator Override` | Để trống = dùng Animator tự dựng theo giới tính (`TuTien_Human_M/F`). |

### Thêm một model mới
1. Bỏ file model (FBX/prefab, **rig Humanoid**) vào `Assets/_Project/Prefabs/Player` (hoặc `Prefabs/NPC` cho NPC).
2. Chạy **Tu Tien → 5. Cập nhật danh mục nhân vật**, hoặc mở `CharacterCatalog.asset` → **Entries** → bấm **+** rồi điền tay.
3. Kiểm tra `Gender` (đoán theo tên có thể sai), chỉnh `Target Height`/`Yaw Offset` nếu cần, điền `Description`.
4. Bấm Play để xem thử.

Chân nhân vật và độ cao được **tự căn theo mặt đất** (không cần chỉnh Y), nên không có tùy chọn "Use As Root" hay "Y Offset" như bản vá 1.2.

### Nếu danh mục trống
Game vẫn chạy: dựng danh mục tạm trong bộ nhớ từ `Player Prefab`/`Default Npc Prefabs` của `WorldBootstrap`, cuối cùng là hình capsule.

---------------------------------------------------------------------

## 4. Animation & Animator

- Controller tự dựng: `Assets/_Project/Resources/Animators/TuTien_Human_M` (nam) và `TuTien_Human_F` (nữ). Giới tính **Khác** dùng controller nam trừ khi model có `Animator Override`.
- Tham số: `Speed` (float), `IsGrounded` (bool), `Dead` (bool), và trigger `Jump`, `Attack`, `Cast`, `CastArea`, `Hit`; thêm `Meditate` (bool) nếu có clip ngồi thiền.
- `CharacterAnimationController` gắn cho **mọi nhân vật** (người chơi, NPC, quái) và **tự nghe sự kiện** đánh thường / niệm chú / đánh diện rộng / trúng đòn / chết / tu luyện, không cần gọi tay.
- **Thiếu tham số nào thì bỏ qua**, không báo lỗi liên tục. Model không có Animator (hình khối) dùng hiệu ứng thủ tục: nảy người khi đánh, đổ xuống khi chết.
- **Ngồi thiền**: nếu chưa có clip, nhân vật ngồi bằng tư thế dựng bằng code. Muốn dùng clip riêng: đặt vào `Assets/_Project/Animations` (tên chứa `Meditat` hoặc `Sit`) rồi chạy **Tu Tien → 4**.
- Đổi animation đánh/chết: mở `TuTien_Human_M/F` → chọn trạng thái → đổi *Motion*. **Đừng chạy mục 4 sau đó** (nó dựng lại từ đầu); mục 0 thì an toàn.
- Quái/NPC dùng controller khác: gán Animator Controller riêng vào prefab của chúng. Điều khiển qua các tham số ở trên.

---------------------------------------------------------------------

## 5. Tùy biến mọi thứ – bảng tra nhanh

> **Quan trọng:** hầu hết hệ thống (CharacterProgression, TimeManager, BiCanhSystem…) được **tạo lúc chạy**, nên không có trên scene để chỉnh trong Inspector. Hãy sửa **giá trị mặc định trong file code** theo bảng dưới (hoặc dùng ScriptableObject cho dữ liệu). Riêng các trường của `WorldBootstrap` chỉnh được trong Inspector.

### 5.1 Dữ liệu game (ScriptableObject – chỉnh bằng Inspector)
Thư mục `Assets/_Project/ScriptableObjects/`:

| Muốn đổi | Asset | Trường chính |
|---|---|---|
| Thời gian lên tầng, độ khó đột phá | `Cultivation/CanhGioi/*.asset` | `expYeuCau`, `tiLeDotPha`, `bonusHP`, `bonusCong`, `linhLucToiDa`, `thienKiepDamage`, `thienKiepSoDot` |
| Sức mạnh/độ hiếm linh căn | `Cultivation/LinhCan/*.asset` | `tocDoTuLuyenMultiplier`, `bonus*`, `tiLeXuatHien` (trọng số, tự chuẩn hóa) |
| Kỹ năng | `Combat/Skills/*.asset` | `heSo`, `linhLucTieuHao`, `hoiChieu`, `tamXa`, `aoe`, `banKinh` |
| Vật phẩm, trang bị | `Items/*.asset` | `bonuses`, `hoiHP`, `expThuong`, `danDoc`, `giaBan`, `doHiem` |
| Công pháp | `CongPhap/*.asset` | `expBonus`, `skillId`, `bonuses`, `minTier`, `giaHoc`, `factionId` |
| Linh thú | `LinhThu/*.asset` | `vaiTro`, `ngoTinh`, tốc độ, hình dạng/màu |
| Môn phái | `Factions/*.asset` | màu, hệ, vùng nhà, quan hệ ban đầu |
| Vùng bản đồ | `Regions/*.asset` | `linhKhiMultiplier`, `center`, `radius`, `minTier/maxTier`, `soLuongQuai`, `monsterName` |

**Thêm mục mới** (vật phẩm, skill, công pháp…): chuột phải trong Project → *Create → TuTien → …*, đặt `id` duy nhất, rồi **kéo asset vào mảng tương ứng trong `Resources/GameDatabase.asset`**. Không làm bước này thì game không thấy asset mới.

⚠ Đừng chạy menu **2** nếu không muốn mất chỉnh sửa.

### 5.2 Giá trị trong code (sửa mặc định rồi lưu file)

| Muốn đổi | File | Trường (mặc định) |
|---|---|---|
| Tốc độ tu luyện cơ bản | `Character/Cultivation/CharacterProgression.cs` | `baseExpPerSecond = 3` |
| Mất tu vi khi đột phá hỏng | cùng file | `expLossOnFail = 0.4` |
| Thời gian Tâm Ma nhẹ | cùng file | `tamMaDuration = 60` giây |
| Cộng dồn sau mỗi lần hỏng (pity) | `Cultivation/CultivationSystem.cs` | `PityPerFail = 0.02` |
| Tốc độ chạy / nhảy | `Player/PlayerController.cs` | `baseSpeed = 5.5`, `jumpForce = 6.5`, `gravity = 18`, `jumpKey = V` |
| Số lần tung lại linh căn khi tạo nhân vật | `UI/HUD.Character.cs` | `FreeRerolls = 3` |
| Tốc độ tự xoay ở màn tạo nhân vật | cùng file | `AutoRotateSpeed = 35` độ/giây |
| Số NPC mỗi môn phái / tán tu | `World/WorldBootstrap.cs` (Inspector) | `npcPerFaction = 6`, `tanTuCount = 6` |
| Tự tải save khi vào game | `WorldBootstrap` (Inspector) | `autoLoadSave` |
| Hiện màn tạo nhân vật khi chơi mới | `WorldBootstrap` (Inspector) | `showCharacterCreation` |
| Seed ngẫu nhiên cố định | `WorldBootstrap` (Inspector) | `seed` (0 = ngẫu nhiên) |
| Độ dài 1 ngày game | `Core/TimeManager.cs` | `secondsPerDay = 240` |
| Quái hồi sinh / cây thuốc hồi | `AI/MonsterSpawner.cs`, `AI/ResourceNode.cs` | `respawnDelay = 25`, `respawnTime = 45` |
| Hệ số ngũ hành | `Data/ElementChart.cs` | `KhacMult = 1.3`, `BiKhacMult = 0.8` |
| Bí Cảnh: giới hạn thời gian, vị trí cổng | `World/BiCanhSystem.cs` | `timeLimit = 600`, `portalPos = (14,0,-14)` |
| Tâm Ma: thời gian đánh | `World/TamMaSystem.cs` | `fightTime = 90` |
| Truy sát: độ trễ, bán kính nhân chứng | `World/CausalityManager.cs` | `huntDelay = 20`, `witnessRadius = 22` |
| Điều kiện lập môn phái | `World/SectManager.cs` | `FoundTierRequired = 3` (tương đương Luyện Khí tầng 4), `FoundCost = 500` |
| Công thành | `World/TerritoryManager.cs` | `SiegeCost = 1000`, `SiegeTime = 300` |
| Chiến tranh môn phái | `World/FactionManager.cs` | điều kiện quan hệ `< -40`, xác suất mỗi ngày `0.35` |
| Nhiệm vụ tối đa cùng lúc | `World/QuestManager.cs` | `MaxActive = 5` |
| Tu luyện offline | `Core/SaveSystem.cs` | `OfflineMaxSeconds = 8 giờ`, `OfflineEfficiency = 0.5` |
| Giữ lại khi luân hồi | `Cultivation/LuanHoiSystem.cs` | `KeepPercent = 0.15` |
| Công thức sát thương | `Combat/DamageSystem.cs` | `Cong × hệSốSkill − Thủ × 0.5` … |
| Chỉ số quái theo cảnh giới | `Character/CharacterFactory.cs` → `CreateMonster` | HP = 40 + bonusHP×0.5; Công = 3 + bonusCong×0.6 |
| Giá bán/giá mua | `Data/DefaultGameData.cs` (hoặc `giaBan` trong asset) | – |

### 5.3 Model, prefab, hình ảnh
Trong object `WorldBootstrap` (Inspector):
- **Player Prefab**: chỉ dùng khi chưa có `Resources/CharacterCatalog` (danh mục nhân vật ở mục 3).
- **Npc Rules / Default Npc Prefabs**: prefab NPC theo môn phái, Hunter, Trưởng lão.
- **Monster Rules / Default Monster Prefabs**: prefab quái theo vùng hoặc hệ ngũ hành.
- **Linh Thu Prefabs**, **Resource Node Prefab**.

Để trống thì game dùng hình khối nguyên thủy (capsule/cầu/hộp) có màu. **Terrain:** xóa object `Ground` rồi thêm Terrain; nhân vật bám đất bằng raycast. Đĩa màu đánh dấu vùng có thể bị đất che.

### 5.4 Giao diện
HUD, túi đồ, môn phái, nhiệm vụ… vẽ bằng IMGUI trong `UI/HUD.cs` (tạm thời cho prototype). Phím tắt chỉnh trong `Update()` của file này. Màn tạo nhân vật: `UI/HUD.Character.cs`. Bảng chỉ số chi tiết: `UI/HUD.Stats.cs`.

### 5.5 Thêm tính năng
Nguyên tắc: **dữ liệu → ScriptableObject**, **logic → script**, **giao tiếp giữa hệ thống → `EventBus`**. Ví dụ thêm nhiệm vụ mới: thêm loại trong `QuestType` và `QuestManager.Offer`, theo dõi tiến độ qua `EventBus`.

---------------------------------------------------------------------

## 6. Cách chơi

### Điều khiển
| PC | Mobile |
|---|---|
| **WASD** di chuyển, **V** nhảy | Joystick trái, nút **Nhảy** |
| **Space** đánh (giữ), **1 / 2** kỹ năng | Nút **Đánh**, hai nút kỹ năng |
| **C** tu luyện / dừng, **B** đột phá | Nút Tu luyện, Đột phá |
| **T** khế ước linh thú, **M** cưỡi, **H** uống Hồi Huyết Đan | Nút Khế ước, Cưỡi, Đan |
| **G** nói chuyện NPC gần nhất | Nút Nói chuyện (hiện khi đứng gần NPC) |
| **I** túi đồ · **K** công pháp · **J** nhiệm vụ · **P** môn phái · **L** lãnh thổ · **F** xếp hạng | Thanh nút phía trên |
| **Tab** camera top-down · **Q/E** hoặc chuột phải xoay camera | Vuốt nửa phải màn hình |
| **F1** menu debug · **Esc** đóng bảng | – |

Khi đang gõ chữ (ô đạo hiệu, tên môn phái…) các phím tắt tạm tắt để không điều khiển nhân vật nhầm.

### Vòng chơi cơ bản
1. **Tạo nhân vật** (tên, giới tính, model, linh căn).
2. **Tu luyện (C)** để tăng tu vi, **đánh quái** để lấy tu vi, linh thạch, vật phẩm. Đi gần **Linh Thảo/rương** là tự nhặt.
3. Khi thanh tu vi đầy, bấm **Đột phá (B)**. Tỷ lệ phụ thuộc cảnh giới, linh căn, đan dược, đan độc. Thất bại mất tu vi và bị Tâm Ma nhẹ, nhưng lần sau dễ hơn (pity).
4. **Đột phá đại cảnh giới** (vd Luyện Khí → Trúc Cơ) có thể gặp **Tâm Ma** (đánh bản sao của chính mình) rồi **Thiên Kiếp** (né các vòng đỏ trước khi sét giáng).
5. Vào vùng **linh khí cao** (Mang Hoang, Hoang Mạc, Đầm Lầy) để tu luyện nhanh hơn nhưng quái mạnh hơn.

### Các hệ thống
- **Linh căn & ngũ hành:** Kim khắc Mộc, Mộc khắc Thổ, Thổ khắc Thủy, Thủy khắc Hỏa, Hỏa khắc Kim. Khắc ×1.3, bị khắc ×0.8. Dị linh căn Lôi/Băng/Phong và Thiên Linh Căn hiếm và mạnh, mỗi loại có kỹ năng riêng.
- **Công pháp (K):** 7 công pháp có phẩm cấp, tăng tốc tu luyện, thêm chỉ số và một kỹ năng. Học từ trưởng lão môn phái (cần thiện cảm ≥ 30 và đủ cảnh giới), bí tịch hoặc phần thưởng.
- **Nhiệm vụ (J):** nói chuyện NPC (G) → *Nhận nhiệm vụ* (diệt yêu, thu thập, đột phá, Bí Cảnh). Hoàn thành để nhận thưởng và tăng thiện cảm môn phái.
- **NPC có trí nhớ:** nhớ bạn đã giúp/tặng quà/đánh/giết, quên dần và truyền tin đồn cho nhau. Giết đệ tử một phái sẽ bị **truy sát** sau ít giây, nhân chứng ghi nhớ.
- **Cửa hàng NPC:** nói chuyện → *Cửa hàng*. Hàng đổi mỗi 3 ngày game, giá phụ thuộc thiện cảm; thiện cảm ≤ −40 thì không bán.
- **Trang bị:** có thuộc tính phụ ngẫu nhiên và **ổ khảm**. Chọn ngọc trong túi → chọn ô trang bị đang mặc để **khảm**. Bảng **Xem chi tiết chỉ số »** (trong Túi đồ) cho biết mỗi chỉ số đến từ nguồn nào.
- **Đan độc:** dùng đan dược tích độc; độc cao làm tu luyện chậm, giảm tỷ lệ đột phá. Dùng *Giải Độc Đan* để giải.
- **Linh thú:** đứng gần linh thú hoang (≤ 5m), bấm **Khế ước (T)** (tốn 30 linh lực). Cho ăn (Linh Thảo/Yêu Đan) để giữ độ vui; lên cấp khi cùng bạn săn quái; **tiến hóa** Phàm → Linh → Tiên bằng Yêu Đan. Thú đói hiệu quả giảm một nửa. Một số thú có thể **cưỡi**.
- **Môn phái của bạn (P):** cần Luyện Khí tầng 4 và 500 linh thạch. Mời NPC gia nhập khi thiện cảm ≥ 30; xây 4 công trình để tăng thu nhập và tu vi đệ tử. **Karma** (công đức/nghiệp lực) ảnh hưởng lòng trung thành.
- **Lãnh thổ (L):** các phái tranh địa bàn theo ngày. Có ≥ 3 đệ tử, đứng trong vùng đối phương và bấm **Công thành** để chiếm; địa bàn cho thu nhập mỗi ngày.
- **Bí Cảnh:** cổng tím gần điểm xuất phát (hướng +x/−z). Gồm 6–8 phòng sinh theo seed (chiến đấu, kho báu, bẫy, suối hồi phục); hạ Boss, bước vào cổng xanh để nhận thưởng. Giới hạn 10 phút, không lưu được bên trong.
- **Luân hồi:** khi chết bạn giữ lại một phần tu vi (15%), nhận Đạo Vận và đổi linh căn. **Phi Thăng** ở đỉnh Hóa Thần hậu kỳ để kết thúc và mở New Game+.
- **Lưu/Tải:** nút *Lưu/Tải* góc dưới trái; save JSON có backup xoay vòng. Có tu luyện **offline** (tối đa 8 giờ, hiệu suất 50%).
- **Thế giới tự vận hành:** 4 môn phái + tán tu, chiến tranh môn phái theo ngày, bảng xếp hạng, tin tức, tuyển đệ tử bù, NPC dùng State Machine + Utility với LOD AI.

### Mẹo mở đầu
- Dùng **F1** để thử nhanh: +1000 tu vi, đầy tu vi, tăng tốc tu luyện/thời gian ×10, +5000 linh thạch, hồi đầy, xóa file save.
- Tặng quà cho NPC để mua đồ rẻ hơn và nhận nhiệm vụ; tránh giết người vô cớ nếu không muốn bị truy sát.
- Giữ vài *Giải Độc Đan* trước khi đột phá lớn.
- Linh căn chỉ tung lại được **trước khi bấm BẮT ĐẦU TU TIÊN**: hãy chọn kỹ.

---------------------------------------------------------------------

## 7. Cấu trúc

```
Assets/_Project/
  Scripts/ (assembly TuTien.Runtime)
    Core/ Data/ Character/ Combat/ Cultivation/ AI/ World/ Items/ Player/ UI/
  Editor/            (menu Tu Tien)
  Tests/EditMode/    (unit test)
  Resources/         (GameDatabase.asset, CharacterCatalog.asset, Animators/, Materials/)
  Prefabs/Player, Prefabs/NPC
  ScriptableObjects/ (sinh tự động)
```

---------------------------------------------------------------------

## 8. Xử lý sự cố

| Triệu chứng | Cách xử lý |
|---|---|
| Vật thể màu hồng | Xóa `Resources/Materials/TuTien_Base.mat` rồi chạy menu **1** (hoặc **0**). |
| Màn tạo nhân vật báo "Chưa có model cho giới tính này" | Chạy menu **5** hoặc thêm model vào danh mục (mục 3). Nếu chỉ có model giới tính khác, đặt `Gender = Khac` để dùng chung. |
| Không thấy nút giới tính **Khác** | Bình thường: nút chỉ hiện khi danh mục có model đặt `Gender = Khac`. |
| Nhân vật quay sai hướng | Chỉnh `Yaw Offset` của model trong danh mục. |
| Nhân vật quá cao/thấp | Chỉnh `Target Height` trong danh mục. |
| Nhân vật không có animation đánh/chết | Kiểm tra model là Humanoid và Animator có controller; thử menu **4** (cẩn thận: ghi đè). Không có Animator thì game dùng hiệu ứng thủ tục. |
| Cảnh báo "không có Animator Controller, dùng hiệu ứng thủ tục" | Chạy menu **0** hoặc **4** để dựng controller, hoặc gán `Animator Override` cho model đó. |
| Muốn animation ngồi thiền riêng (thay tư thế dựng bằng code) | Đặt clip vào `Assets/_Project/Animations` (tên chứa `Meditat`/`Sit`) rồi chạy menu **4**. |
| Chữ tiếng Việt thiếu dấu | Font mặc định thiếu glyph: đặt font Unicode riêng trong `Fx.DefaultFont`. |
| Số liệu bị về mặc định | Có thể đã chạy menu **2**. Khôi phục từ Git/backup. |
| Muốn xóa save | Menu **Mở thư mục save**, xóa `save.json` (hoặc F1 → Xóa file save). |
| Chơi lại vẫn không hiện màn tạo nhân vật | Save cũ đã có nhân vật: xóa save, hoặc dùng *Đổi nhân vật / giới tính* trong Túi đồ. |

---------------------------------------------------------------------

## 9. Thay đổi trong bản 1.1 hoàn chỉnh (tích hợp từ bản vá 1.2)

**Đã tích hợp từ 1.2 (1.1 trước đây chưa có):**
- **Tung lại linh căn** ngay màn tạo nhân vật (3 lần, chỉ khi tạo lần đầu); hiển thị tên, độ hiếm, mô tả, hệ số tu luyện; đồng bộ chỉ số, máu, vòng hào quang và kỹ năng.
- **Giới tính "Khác"**: thêm vào enum `Gender` (giữ nguyên giá trị Nam=0, Nữ=1 nên **save cũ vẫn đọc đúng**); model "Khác" dùng chung cho mọi giới tính; nút chỉ hiện khi danh mục có model "Khác".
- **Xoay model** bằng thanh trượt và chế độ **Tự xoay** (thay cho hai nút giữ chuột).
- Tùy chọn **`showCharacterCreation`** trên `WorldBootstrap` để bỏ qua màn tạo nhân vật.
- **Công cụ Editor an toàn hơn**: *Setup All* chỉ tạo phần còn thiếu và báo cáo kết quả (trước đây nó **tự ghi đè** dữ liệu ScriptableObject và dựng lại Animator); các mục ghi đè (2, 3, 4) có nhãn **(GHI ĐÈ)** và hỏi xác nhận; mục 5 báo số model đã quét; Android log thêm minSdk 26; scene có sẵn nhưng chưa vào Build Settings sẽ được thêm.
- **Unit test mới**: lọc danh mục theo giới tính (có "Khác"), thứ tự ưu tiên khi `Resolve`, giá trị số của `Gender`, `GameState` mặc định và lưu/đọc giới tính "Khác".
- **Tài liệu**: README này (hướng dẫn menu, tùy biến, cách chơi, xử lý sự cố) dựa trên README 1.2, đã sửa cho khớp hệ thống của 1.1.

**Không lấy từ 1.2 vì 1.1 đã có sẵn và tốt hơn:**
- Nối animation đánh/niệm chú/trúng đòn/chết, animation đi bộ cho NPC/quái, nút Nhảy trên cảm ứng, khóa phím khi tạo nhân vật, danh sách tĩnh `CharacterCombat.All`/`LinhThuController.All`, tương thích Unity 6 (`FindAnyObjectByType`, `NamedBuildTarget`, minSdk 26): 1.1 đều đã có, và hoàn thiện hơn (animation tự nghe sự kiện, hiệu ứng thủ tục khi thiếu Animator, thêm `CastArea`/`Meditate`).
- `PlayerModelCatalog` (`Use As Root`, `Y Offset`, `Scale`): chỉ cần cho cách đặt nhân vật bằng độ cao cố định của 1.2. Bản 1.1 tự bám mặt đất (`Ground`) và tự co giãn theo `Target Height`, nên `CharacterCatalog` hiện có đã đủ.

**Có sẵn từ 1.1:** bám đất/Terrain, ngoại hình NPC ổn định theo tên + tô màu môn phái, camera chặn vật cản, bảng chỉ số chi tiết (`StatReport`), đổi nhân vật ngay trong game, dựng Animator nam/nữ tự động.

Chưa có trong bản này: model quái/linh thú/cây (bạn tự thêm), VFX/SFX, tutorial, uGUI.

---------------------------------------------------------------------

## 10. Lộ trình tiếp theo
1. Thay primitive bằng model low-poly, uGUI/UI Toolkit cổ phong, VFX/SFX, font tiếng Việt tùy chỉnh (nếu font mặc định thiếu dấu).
2. Chuyển AI sang Job System/Burst khi vượt ~200 NPC; thêm Unity Terrain theo `RegionData`.
3. Addressables, Localization.
4. Build Android: menu **Tu Tien → Cấu hình Android**, rồi Build Settings.

## Lưu ý
- Code được viết và rà soát không qua trình biên dịch Unity trong môi trường tạo; nếu có lỗi nhỏ khi mở lần đầu, hãy gửi log Console để sửa.
- IMGUI cho HUD là giải pháp prototype; nên thay bằng uGUI ở giai đoạn sau.
