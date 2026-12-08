# GIẢI THÍCH CHI TIẾT ĐẦY ĐỦ CẢ CODE VÀ GAME – YÊU MA LỤC (`GameCki`)

Tài liệu kỹ thuật toàn diện giải thích **từ A đến Z cả phần Game Design lẫn toàn bộ Mã nguồn C#** (`59` file script với **`18.344` dòng mã**, `12` scene build, `59` `ScriptableObject` và `21` tệp âm thanh) của dự án **Yêu Ma Lục**.

---

## MỤC LỤC
1. [Tổng quan dự án & Công nghệ](#1-tổng-quan-dự-án--công-nghệ)
2. [Phần A: Giải thích chi tiết về Game (Gameplay & Luật chơi)](#2-phần-a-giải-thích-chi-tiết-về-game-gameplay--luật-chơi)
   - [2.1. Vòng lặp gameplay cốt lõi (Core Loop)](#21-vòng-lặp-gameplay-cốt-lõi-core-loop)
   - [2.2. Tiền tệ, Thể lực, Hoạt lực & Đường cong cấp độ](#22-tiền-tệ-thể-lực-hoạt-lực--đường-cong-cấp-độ)
   - [2.3. Danh sách 13 Tướng & 4 Yêu Quái](#23-danh-sách-13-tướng--4-yêu-quái)
   - [2.4. Công thức Chỉ số, Nâng cấp, Đột phá, Tăng sao & Chiến lực](#24-công-thức-chỉ-số-nâng-cấp-đột-phá-tăng-sao--chiến-lực)
   - [2.5. Hệ thống Trang bị, Cửa hàng & Chiêu mộ (Gacha)](#25-hệ-thống-trang-bị-cửa-hàng--chiêu-mộ-gacha)
   - [2.6. Chiến dịch 100 ải & Luật chiến đấu 6v6](#26-chiến-dịch-100-ải--luật-chiến-đấu-6v6)
3. [Phần B: Giải thích chi tiết toàn bộ Code (`59` Script C#)](#3-phần-b-giải-thích-chi-tiết-toàn-bộ-code-59-script-c)
   - [3.1. Kiến trúc 4 tầng & Luồng dữ liệu](#31-kiến-trúc-4-tầng--luồng-dữ-liệu)
   - [3.2. Nhóm `Data/` (11 file – 1.207 dòng)](#32-nhóm-data-11-file--1207-dòng)
   - [3.3. Nhóm `Core/` (5 file – 2.108 dòng)](#33-nhóm-core-5-file--2108-dòng)
   - [3.4. Nhóm `Battle/` (4 file – 3.038 dòng)](#34-nhóm-battle-4-file--3038-dòng)
   - [3.5. Nhóm `UI/` (33 file – 10.440 dòng)](#35-nhóm-ui-33-file--10440-dòng)
   - [3.6. Nhóm `Audio/` & Root (5 file – 476 dòng + `AudioManager`)](#36-nhóm-audio--root-5-file--476-dòng--audiomanager)
   - [3.7. Nhóm `Editor/` (`GameDataGenerator.cs` – 1.075 dòng)](#37-nhóm-editor-gamedatageneratorcs--1075-dòng)
4. [Danh sách 12 Scene build & Thiết lập màn hình](#4-danh-sách-12-scene-build--thiết-lập-màn-hình)
5. [Lưu trữ dữ liệu, Bảo toàn GitHub & Mẹo vận hành](#5-lưu-trữ-dữ-liệu-bảo-toàn-github--mẹo-vận-hành)

---

## 1. Tổng quan dự án & Công nghệ

- **Engine**: Unity 6 (`6000.3.13f1`)
- **Thể loại**: Turn-based Card RPG 2D (nhập vai thẻ tướng chiến đấu theo lượt).
- **Nền tảng đích**: Android màn hình dọc (**Portrait** chuẩn tham chiếu `1080×1920`, `AndroidMinSdkVersion: 25`, ARM64).
- **Thư viện sử dụng (`Packages/manifest.json`)**:
  - `com.unity.render-pipelines.universal` (`17.3.0`) – URP dựng hình tối ưu cho thiết bị di động.
  - `com.unity.ugui` (`2.0.0`) – Canvas, ScrollRect, Button, TextMeshPro (dùng font `Fz-Thu-Phap-Giao-Long-Full SDF` hỗ trợ đủ dấu tiếng Việt).
  - `com.unity.inputsystem` (`1.19.0`) – Input System mới (`Pointer.current`).
  - `com.unity.2d.animation` (`13.0.4`), `2d.aseprite` (`3.0.1`), `2d.psdimporter` (`12.0.1`), `2d.sprite` (`1.0.0`), `timeline` (`1.8.12`), `particlesystem`, `audio`, `jsonserialize`.

```text
GameCki/
├── Assets/
│   ├── Scripts/               (Tổng cộng 59 file C# | 18.344 dòng mã)
│   │   ├── GlobalTapSound.cs  (1 file  | 112 dòng)    -> Tiếng chạm UI toàn cục
│   │   ├── Audio/             (4 file  | 364 dòng)    -> BGM, SFX, Audio Gacha, Audio Combat
│   │   ├── Battle/            (4 file  | 3.038 dòng)  -> Models, Simulation thuần, Controller, UnitView
│   │   ├── Core/              (5 file  | 2.108 dòng)  -> PlayerDataManager, AudioManager, Transition, Progress, Context
│   │   ├── Data/              (11 file | 1.207 dòng)  -> GameDatabase, GameEnums, PlayerData & các ScriptableObject
│   │   ├── Editor/            (1 file  | 1.075 dòng)  -> GameDataGenerator (8 menu tự động sinh dữ liệu)
│   │   └── UI/                (33 file | 10.440 dòng) -> Controller 12 màn hình, popup, hiệu ứng nền, Responsive
│   ├── Scenes/                (12 scene build: loadingscene -> UICombat)
│   ├── Resources/Data/        (59 tệp .asset: GameDatabase, Heroes, Monsters, Items, Catalogs, Configs)
│   └── Sound/                 (21 tệp âm thanh; 10 tệp chính thức đang gắn hoạt động)
├── Packages/manifest.json
└── ProjectSettings/
```

---

## 2. Phần A: Giải thích chi tiết về Game (Gameplay & Luật chơi)

### 2.1. Vòng lặp gameplay cốt lõi (Core Loop)
1. **Chiêu mộ (`sumscreen`) & Ghép mảnh (`dogiamscreen`)**: Dùng *Chiêu Yêu Phiên* hoặc *Kim Nguyên Bảo (KNB)* quay tướng mới và mảnh tướng; đủ mảnh có thể ghép tướng trong Đồ Giám.
2. **Bồi dưỡng & Trang bị (`updatehero`)**: Dùng *Yêu Linh Đan* tăng cấp, *Đá Đột Phá* vượt trần cấp, mảnh tướng tăng sao và gắn 4 ô trang bị để tăng Chiến lực.
3. **Xếp Trận 6 ô (`heroscreen`)**: Sắp tối đa 6 vị trí chia thành **Hàng trước (Ô 1–3)** chống chịu và **Hàng sau (Ô 4–6)** sát thương/hỗ trợ/khống chế.
4. **Chinh chiến 100 ải (`phubanscreen` $\rightarrow$ `MHoi1` $\rightarrow$ `UICombat`)**: Tiêu hao `5` Thể lực mỗi ải, tự động giao tranh theo lượt tối đa 20 hiệp, nhận EXP, Bạc, KNB lần đầu và đồ rơi; tích đủ `10 / 20 / 30` sao mỗi Hồi để mở 3 Rương mốc sao.

### 2.2. Tiền tệ, Thể lực, Hoạt lực & Đường cong cấp độ
- **KNB (`gold`)**: Tiền cao cấp khởi đầu `500`, mua đạo cụ và quay Gacha (`200 KNB/lượt`, `1800 KNB/10 lượt`).
- **Bạc (`silver`)**: Tiền cơ bản khởi đầu `50.000`, dùng tăng sao tướng.
- **Thể lực (`stamina`)**: Tối đa `100`, tự động hồi **+1 điểm / 5 phút (`300 giây`)** theo đồng hồ thực UTC; đánh ải trừ `5` điểm.
- **Hoạt lực (`activity`)**: Tối đa `60`, hồi **+1 điểm / 6 phút (`360 giây`)**.
- **Mở khóa 6 ô đội hình theo Cấp người chơi (`FormationSlotUnlockLevels`)**: Ô 1 (Lv.`1`), Ô 2 (Lv.`5`), Ô 3 (Lv.`10`), Ô 4 (Lv.`15`), Ô 5 (Lv.`20`), Ô 6 (Lv.`25`).
- **Đường cong EXP (`PlayerData.GetExpRequiredForLevel`)**:
  - Dưới Lv.`25`: cần `100 × lv` EXP (lên nhanh giai đoạn đầu để mở đủ 6 ô đội hình).
  - Từ Lv.`25` trở lên: `over = lv - 24`, cần `2500 + over × 1000 + over × (over - 1) × 350`.

### 2.3. Danh sách 13 Tướng & 4 Yêu Quái
Mỗi tướng thuộc 1 trong 3 phe (**Yêu**, **Ma**, **Quỷ**), 5 độ hiếm (**N, R, SR, SSR, UR**) và 4 vai trò (**Tank, Damage, Support, Control**):

| Mã (`heroId`) | Tên tướng | Phe | Bậc | Vai trò | HP / ATK / DEF / SPD nền | Đánh thường / Tuyệt kỹ Nộ |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `hero_conhau` | Con Hẩu | Yêu | R | Damage | 1363 / 249 / 74 / 66 | Linh Hầu Kích / Loạn Côn Xé Giáp |
| `hero_quancu` | Quận Cú | Yêu | R | Tank | 1769 / 172 / 105 / 56 | Cổ Thú Chùy / Huyền Giáp Hộ Chủ |
| `hero_ruayeu` | Rùa Yêu | Yêu | R | Tank | 1769 / 172 / 105 / 56 | Thiết Quy Đụng / Bất Động Minh Giáp |
| `hero_quanma` | Quan Ma | Ma | R | Damage | 1363 / 249 / 74 / 66 | Ma Hỏa Tiễn / Địa Ngục Ma Viêm |
| `hero_macay` | Ma Cây | Ma | R | Tank | 1769 / 172 / 105 / 56 | Độc Đằng Quất / Huyết Thụ Hấp Tinh |
| `hero_yeuke` | Yêu Kê | Yêu | SR | Damage | 1880 / 348 / 101 / 74 | Kim Kê Mổ / Phá Hiểu Trảm |
| `hero_bachmuc` | Bách Mục Quỷ | Quỷ | SR | Control | 1840 / 312 / 101 / 81 | Tà Nhãn Quang / Bách Mục Trấn Hồn |
| `hero_hoyeu` | Hồ Yêu | Yêu | SSR | Control | 2530 / 426 / 135 / 90 | Mị Hồn Ấn / Cửu Vĩ Mị Hoặc |
| `hero_thantrung` | Thần Trùng | Yêu | SSR | Support | 2915 / 394 / 156 / 83 | Linh Trùng Châm / Thần Trùng Tế Thế |
| `hero_yeuho` | Yêu Hổ | Yêu | SSR | Damage | 2585 / 476 / 135 / 82 | Hổ Trảo / Bạch Hổ Phá Quân |
| `hero_mamecon` | Ma Mẹ Con | Ma | SSR | Support | 2915 / 394 / 156 / 83 | Oán Linh Khiển / Song Hồn Cộng Hưởng |
| `hero_quydaxoa` | Quỷ Dạ Xoa | Quỷ | SSR | Damage | 2585 / 476 / 135 / 82 | Dạ Xoa Đao / U Minh Xuyên Giáp |
| `hero_quytannuong` | Quỷ Tân Nương | Quỷ | SSR | Control | 2530 / 426 / 135 / 90 | Hồng Lệ Trảo / Oán Hồn Nguyền Rủa |

**4 Yêu Quái địch (`Assets/Resources/Data/Monsters/`):**
- `monster_yeuco` (**Yêu Cò**, Yêu): `750 / 125 / 42 / 60` – Thủy Tán Kích / Linh Yến Loạn Vũ
- `monster_lanyeu` (**Lân Yêu**, Yêu): `2100 / 220 / 80 / 64` – Lân Trảo / Lôi Nộ Xung Kích
- `monster_quytuong` (**Quỷ Giáp Tướng**, Ma): `3200 / 250 / 125 / 58` – Hắc Thiết Trảm / Ma Giáp Trấn Hồn
- `monster_chuotquy` (**Chuột Quỷ**, Quỷ): `2800 / 265 / 100 / 70` – Phù Chú Trượng / Ám Chú Bách Quỷ
- Bậc quái (`MonsterTier`): `Normal` ($\times 1.0$), `Elite` (HP $\times 1.45$, ATK $\times 1.28$, DEF $\times 1.25$, SPD $+4$), `Boss` (HP $\times 1.85$, ATK $\times 1.42$, DEF $\times 1.35$, SPD $+8$).

### 2.4. Công thức Chỉ số, Nâng cấp, Đột phá, Tăng sao & Chiến lực
- **Chỉ số tướng ở cấp $L$, bậc đột phá $B$ ($0..10$), số sao $S$ ($0..5$)**:
  - `tierMult = 1 + B × breakPerTier + S × starBonus` (lấy hệ số theo `HeroRarity` từ `RarityConfigSO`).
  - `HP / ATK / DEF = Round((base + (L - 1) × perLevel) × tierMult)`.
  - `SPD = Round(baseSpd + (L - 1) × spdPerLevel + B × 3)`.
  - Cộng thẳng `bonusHp`, `bonusAtk`, `bonusDef`, `bonusSpd` của 4 món trang bị đang mặc.
- **Chiến lực (`HeroDataSO.CalculateCombatPower`)**:

$$\text{Power} = \left\lfloor \frac{\text{HP}}{5} \right\rfloor + \text{ATK} \times 2 + \text{DEF} \times 2 + \text{SPD} \times 5$$

- **Nâng cấp (`HeroUpgradeConfig.asset`)**:
  - Cấp cơ bản tối đa `100`; mỗi Sao cộng thêm `+20` cấp trần (tối đa Lv.`200`).
  - Đột phá `10` bậc tại các mốc Lv.`20, 40, ..., 200` tốn `15, 30, ..., 150` *Đá Đột Phá*.
  - Tăng sao `1..5` tốn `30 / 90 / 150 / 210 / 270` mảnh + `5.000 / 10.000 / 15.000 / 20.000 / 25.000` Bạc.
  - Cấp kỹ năng = `Mathf.Clamp(starLevel + 1, 1, 6)` (`Lv.1..Lv.6`), mỗi cấp tăng `+10%` cho `damageMultiplier` và `effectValue`.

### 2.5. Hệ thống Trang bị, Cửa hàng & Chiêu mộ (Gacha)
- **12 Trang bị (4 ô × 3 bậc `R / SR / SSR`)**:
  - **Vũ Khí**: *Thanh Phong Kiếm* (R), *Phá Thiên Kích* (SR), *Thiên Cương Đao* (SSR).
  - **Giáp**: *Thanh Văn Giáp* (R), *Huyền Thiết Khải* (SR), *Long Lân Chiến Bào* (SSR).
  - **Giày**: *Vân Hành Hài* (R), *Truy Phong Ngoa* (SR), *Lăng Ba Bộ* (SSR).
  - **Trang Sức**: *Linh Ngọc Bội* (R), *U Minh Liên* (SR), *Chân Long Châu* (SSR).
- **Cửa hàng Đạo Cụ (`daocuscreen`)**: `Chiêu Yêu Phiên` (`200 KNB`), `Long Châu` và `Hồn Đăng` áp dụng **giá bậc thang** (`5` lần đầu `25 KNB`, từ lần `6` tăng thành `50 KNB`).
- **Cửa hàng Quà (`quascreen`)**: `7` gói nạp KNB giả lập từ `60 KNB` (`22.000đ`) tới `6480 KNB` (`2.199.000đ`).
- **Gacha (`sumscreen`)**: `pityGuaranteeCount = 30` lượt chắc chắn ra SSR; `fullHeroChance = 0.25f` (`25%` rơi tướng hoàn chỉnh, `75%` rơi `{1, 3, 5}` mảnh).

### 2.6. Chiến dịch 100 ải & Luật chiến đấu 6v6
- **Chiến dịch (`CampaignCatalog.asset`)**: `10 Hồi × 10 Ải = 100 ải`, mỗi ải tốn `5` Thể lực. Đánh giá sao thắng: `0` tướng chết = `3★`, `1` chết = `2★`, $\ge 2$ chết = `1★`. Hết `20` hiệp chưa hạ hết địch $\rightarrow$ Xử thua (`0★`).
- **Thứ tự lượt**: Sắp theo `SPD` giảm dần $\rightarrow$ ưu tiên phe Player $\rightarrow$ `slotIndex` nhỏ hơn.
- **Nộ (`Rage`)**: Đánh thường cộng `rageGainOnAttack` (mặc định `+50`), trúng đòn cộng `+15` (`RageOnHit`), tối đa tràn `5 × maxRage`. Đủ `maxRage` (`100`) tự tung Tuyệt kỹ.
- **Sát thương & Giảm trừ giáp**: `raw = EffectiveAtk × damageMultiplier × variance(0.95..1.05)` ($\times 1.50$ nếu chí mạng `BaseCritChance = 15%`), sau đó nhân giảm trừ giáp:

$$\text{Mitigation} = \frac{300}{300 + \text{EffectiveDef}}$$

---

## 3. Phần B: Giải thích chi tiết toàn bộ Code (`59` Script C#)

### 3.1. Kiến trúc 4 tầng & Luồng dữ liệu

```mermaid
flowchart TB
    UI["1. Tầng Giao diện & Scene (Scripts/UI - 33 file, 10.440 dòng)\n12 màn hình + Popup + Hiệu ứng nền + Responsive"]
    CORE["2. Tầng Core & Audio (Core 5 file, 2.108 dòng | Audio + Root 5 file, 476 dòng)\nPlayerDataManager | AudioManager | SceneTransitionManager | CampaignProgress"]
    BATTLE["3. Tầng Chiến đấu (Scripts/Battle - 4 file, 3.038 dòng)\nBattleModels -> BattleSimulation (Logic thuần) -> BattleController -> BattleUnitView"]
    DATA["4. Tầng Dữ liệu & Editor (Data 11 file, 1.207 dòng | Editor 1 file, 1.075 dòng)\nGameDatabase + 59 ScriptableObject | player_data.json & PlayerPrefs"]

    UI --> CORE
    UI --> BATTLE
    CORE --> DATA
    BATTLE --> DATA
```

**Hai mẫu thiết kế (Design Pattern) xương sống của code:**
1. **Event-driven UI (`OnDataChanged`, `OnPlayerLevelUp`)**: Giao diện không tự sửa tiền/cấp hay lưu file JSON. Mọi thay đổi đều đi qua `PlayerDataManager`, khi xong sẽ phát `OnDataChanged` để các UI đang mở (`SharedResourceBarUI`, `HeroScreenUI`, `UpdateHeroUI`, `BagUI`, `DaoCuShopUI`...) tự làm mới đồng bộ.
2. **Tách Pure Simulation khỏi View (`BattleSimulation` vs `BattleController`)**: `BattleSimulation.Simulate(...)` là hàm tĩnh không phụ thuộc khung hình (`MonoBehaviour`), tính một mạch toàn bộ trận đấu thành danh sách `BattleActionEvent`. Nhờ vậy tính năng **x2 tốc độ (`Time.timeScale = 2f`)**, **Tạm dừng (`Time.timeScale = 0f`)** và **Bỏ qua (`SkipToResult`)** hoạt động chuẩn xác tuyệt đối.

---

### 3.2. Nhóm `Data/` (`11` file – `1.207` dòng)

1. **`GameEnums.cs` (`100` dòng)**:
   - Chứa toàn bộ `enum` phân loại (`HeroFaction`, `HeroRarity`, `HeroRole`, `ItemCategory`, `EquipmentSlotType`, `ShopCurrencyType`, `MonsterTier`, `SkillTargetType` 8 kiểu, `SkillEffectType` 10 kiểu) và class `[Serializable] SkillConfig` (`skillName`, `targetType`, `damageMultiplier`, `effectType`, `effectChance`, `effectValue`, `effectDuration`).
2. **`GameDatabase.cs` (`229` dòng)**:
   - Singleton `ScriptableObject` tại `Resources/Data/GameDatabase.asset`.
   - Hàm `BuildLookup()` lập 3 `Dictionary` (`heroMap`, `monsterMap`, `itemMap`) không phân biệt hoa thường (`OrdinalIgnoreCase`) cho các hàm tra cứu `GetHero`, `GetMonster`, `GetItem`, `GetHeroesByFaction`, `GetItemsByCategory`, `GetHeroMaxLevel`, `GetFragmentForHero`.
3. **`HeroDataSO.cs` (`137` dòng)**:
   - Lưu thông số nền, hình ảnh (`cardSprite`, `portraitSprite`, `avatarSprite`) và kỹ năng của tướng.
   - Các hàm quan trọng: `GetStats(level, breakthroughTier, starLevel, out ...)`, `CalculateCombatPower(...)`, `GetSkillLevel(starLevel)`, `GetSkillPowerScale(starLevel)`, `GetScaledNormalSkill`, `GetScaledRageSkill`.
4. **`MonsterDataSO.cs` (`64` dòng)**:
   - Lưu thông số quái vật/boss (`monsterId`, `tier`, `battleScale`, `baseHp/Atk/Def/Spd`, `hpPerLevel/...`) và `GetStats(stageLevel, out ...)` tự nhân hệ số `Normal/Elite/Boss` + `CalculateCombatPower`.
5. **`ItemDataSO.cs` (`49` dòng)**:
   - Định nghĩa vật phẩm/mảnh/rương/trang bị (`category`, `equipSlot`, `bonusHp`, `bonusAtk`, `bonusDef`, `bonusSpd`, `staminaRestore`, `isChest`) và `GetEquipmentPower()`.
6. **`HeroUpgradeConfigSO.cs` (`133` dòng)**:
   - Lưu `BreakthroughTierCost` (10 bậc) và `StarUpTierCost` (5 bậc); cung cấp `GetEffectiveMaxLevel`, `GetLevelUpCost`, `GetBreakthroughCost`, `GetStarUpCost`.
7. **`RarityConfigSO.cs` (`115` dòng)**:
   - Lưu khung thẻ (`cardFrameSprite`), khung item (`itemFrameSprite`), màu chủ đạo, trần cấp và hệ số thưởng đột phá/sao cho 5 bậc hiếm.
8. **`ShopCatalogSO.cs` (`49` dòng)**:
   - Chứa `ShopOfferEntry` (hỗ trợ giá bậc thang `tier1Limit`, `tier1Price`, `tier2Price` với hàm `GetCurrentPrice(purchasedCount)`) và `KbnPackEntry`.
9. **`SummonPoolSO.cs` (`94` dòng)**:
   - Chứa `SummonPoolEntry` (tướng + trọng số `weight`), `singlePullGoldCost = 200`, `tenPullGoldCost = 1800`, `pityGuaranteeCount = 30`, `fullHeroChance = 0.25f`, `fragmentDropAmounts = {1, 3, 5}`.
10. **`CampaignCatalogSO.cs` (`80` dòng)**:
    - Phân cấp `ChapterConfig` $\rightarrow$ `StageConfig` (quái, thể lực, lực chiến khuyến nghị, thưởng EXP/Bạc/KNB đầu, đồ rơi) & `MilestoneChestConfig` (`10 / 20 / 30` sao); cung cấp `GetChapter`, `GetStage`.
11. **`PlayerData.cs` (`157` dòng)**:
    - Định nghĩa schema lưu JSON: `OwnedHeroData` (chỉ số riêng + 4 ID trang bị đang mặc), `InventoryItemData`, `ShopPurchaseRecord`, `ChapterProgressData` (`stageStars[10]`, `claimedChests[3]`), `PlayerData` (`formationSlots[6]`, `FormationSlotUnlockLevels`, `GetExpRequiredForLevel`, `FormatCompactNumber` đổi `100.000+` sang `vạn`, `100.000.000+` sang `ức`, và `CreateDefault()`).

---

### 3.3. Nhóm `Core/` (`5` file – `2.108` dòng)

1. **`PlayerDataManager.cs` (`1.666` dòng)** – Bộ não quản lý toàn bộ tiến trình người chơi:
   - **Vòng đời & Persistence**: `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] AutoBootstrap` tạo singleton `DontDestroyOnLoad`; `Load()` đọc `Application.persistentDataPath/player_data.json` qua `JsonUtility` (nếu chưa có gọi `PlayerData.CreateDefault()`), chạy `SanitizeLoadedData()` đảm bảo đủ 10 `ChapterProgressData` và không null; `Save()` ghi JSON xuống đĩa trong `OnApplicationPause` / `OnApplicationQuit` / sau giao dịch.
   - **Hồi phục thời gian thực (`Update` & `ProcessTimeRegeneration`)**: Tính khoảng trôi `DateTime.UtcNow.Ticks` qua `RegenerateResource` để hồi `+1 Thể lực / 300s` và `+1 Hoạt lực / 360s`.
   - **Tài nguyên & Cấp độ**: `AddExp` kiểm tra tăng cấp liên hoàn, cộng thưởng Thể lực khi lên cấp và phát `OnPlayerLevelUp(PlayerLevelUpInfo)` kích hoạt `PlayerLevelUpPopup`; các hàm `AddSilver/SpendSilver`, `AddGold/SpendGold`, `TrySpendStamina`, `TrySpendActivity`.
   - **Tướng & Nâng cấp**: `AddOrDuplicateHero` (nếu đã sở hữu tướng sẽ tự quy đổi mảnh), `LevelUpHero`, `BreakthroughHero`, `StarUpHero`, `TryUnlockHeroFromFragments` (cộng thêm `CodexActivationGoldReward = 100` KNB lần đầu).
   - **Trang bị**: `EquipItem`, `UnequipItem`, `GetEquippedHeroNames`, và `EquipItemFromHero(targetHeroInstanceId, sourceHeroInstanceId, equipItemId)` chuyển trang bị trực tiếp giữa 2 tướng.
   - **Gacha, Shop & Chiến dịch**: `SummonHeroes(count, ...)` xử lý quay vé/KNB và đếm `summonPityCount`; `BuyShopOffer` xử lý giá bậc thang; `ClaimChapterChest` mở rương sao; `RecordStageClear` lưu sao cao nhất từng ải.
2. **`AudioManager.cs` (`187` dòng)**: Trung tâm quản lý âm lượng `PlayerPrefs` (`BGM_VOLUME = 0.62f`, `SFX_VOLUME = 1.0f`), điều phối `BgmAudioPlayer` + `SfxAudioPlayer`, cung cấp `HasPersistentAudioSourceListener` và `ShouldPlayUiClickInCode`.
3. **`SceneTransitionManager.cs` (`151` dòng)**: Tự tạo Canvas phủ đen `sortingOrder = 9999`, chạy coroutine `TransitionRoutine` fade-out $\rightarrow$ `SceneManager.LoadSceneAsync` $\rightarrow$ đợi 1 frame layout $\rightarrow$ fade-in.
4. **`CampaignProgress.cs` (`73` dòng)**: Lưu `CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER` (`1..10`) và `CAMPAIGN_PENDING_UNLOCK_FROM` trong `PlayerPrefs`, cung cấp `IsChapterUnlocked`, `CompleteChapter`, `ClearPendingUnlock`.
5. **`HeroSelectionContext.cs` (`31` dòng)**: Giữ `SelectedHeroInstanceId` / `SelectedHeroId` truyền từ `heroscreen` sang `updatehero`.

---

### 3.4. Nhóm `Battle/` (`4` file – `3.038` dòng)

1. **`BattleModels.cs` (`190` dòng)**:
   - Chứa `BattleSide` (`Player`/`Enemy`), `BattleEventType` (`RoundStart`, `StatusTick`, `StunSkip`, `SkillCast`, `UnitDefeated`, `BattleEnd`), `BattleStatusEffect`, `BattleUnitState` (tính `EffectiveAtk` từ `AttackBuff`, `EffectiveDef` từ `DefenseBreak` giới hạn tối đa giảm 85%), `BattleTargetHit`, `BattleActionEvent`, `BattleOutcome`.
2. **`BattleSimulation.cs` (`919` dòng)**:
   - `Simulate(chapter, stage, playerData, db, randomSeed)`: Tạo danh sách `players` và `enemies`, clone trạng thái ban đầu vào `initialPlayerUnits`/`initialEnemyUnits`. Lặp tối đa `MaxRounds = 20`: sắp thứ tự hành động theo `SPD`, xử lý DoT đầu lượt (`Burn`/`Poison`), kiểm tra `IsStunned`, chọn `rageSkill` hoặc `normalSkill`, tiêu hao/tích Nộ, gọi `ResolveTargets` (`FindSingleTarget` ưu tiên đúng cột `slotIndex % 3` ở hàng trước/sau trước khi lan sang cột khác), chạy `ExecuteAllySkill` (hồi máu, tạo khiên, buff công) hoặc `ExecuteOffensiveSkill` (tính sát thương, chí mạng, giảm trừ giáp `300/(300+DEF)`, trừ vào khiên trước rồi tới HP, cộng `+15` Nộ cho mục tiêu bị đánh, áp dụng hiệu ứng phụ, hút máu `Lifesteal`).
   - `FinalizeOutcome` & `ApplyOutcome`: Chấm `1–3` sao theo số tướng sống sót và cộng thưởng EXP/Bạc/KNB/đồ rơi vào `PlayerDataManager`.
3. **`BattleController.cs` (`1.144` dòng)**:
   - Nhận `BattleOutcome`, dựng 2 đội hình 6 ô (`BuildTeamSlots`), chạy `PlayBattleRoutine` duyệt từng `BattleActionEvent`.
   - `PlayRageCutInRoutine`: Chớp banner tên Tuyệt kỹ Nộ ở giữa màn hình trước khi đánh.
   - `FlyAttackEffectsAndImpact` & `SpawnFloatingText`: Tạo đường bay năng lượng, hạt nổ trúng đòn và số sát thương/hồi máu bay lên.
   - `SkipToResult()` & `SnapToFinalState()`: Ngắt Coroutine đang chạy, đẩy ngay toàn bộ đơn vị về trạng thái cuối `finalPlayerUnits`/`finalEnemyUnits` và gọi `FinishBattle` mở popup kết quả.
4. **`BattleUnitView.cs` (`785` dòng)**:
   - Gắn vào mỗi ô `UniSlot.prefab` trên sân: đồng bộ ảnh thẻ, thanh HP, thanh Khiên (`EnsureShieldBar`), thanh Nộ & hiển thị tràn nộ (`EnsureRageOverflowUI`), hiệu ứng rung/lắc (`PlayHitMotion`, `AnimateShake`), lao người (`PlayAttackMotion`, `AnimateLunge`) và hào quang tụ Nộ (`PlayRageChargeMotion`).

---

### 3.5. Nhóm `UI/` (`33` file – `10.440` dòng)

#### Cụm 1 – Khởi động, Sảnh chính & Điều hướng (`7` file)
- **`LoadingManager.cs` (`155` dòng)**: Chạy thanh tiến trình `2s` tới `100%` trong `RunLoadingSequence`, chờ `0.15s` rồi **tự động** gọi `TransitionToNextScene` fade sang `mainscreen` (đã gỡ bỏ nút `Vaogaem` thủ công).
- **`MainScreenUI.cs` (`329` dòng)**: Điều khiển HUD sảnh, xác nhận đặt tên khởi tạo lần đầu (`OnStarterConfirmClicked`), popup Cài đặt âm thanh với 2 thanh trượt đồng bộ qua `SetValueWithoutNotify` và `ApplyFallbackVolumes`.
- **`BottomTabManager.cs` (`175` dòng)**: Thanh 5 tab dưới đáy màn hình (`Sảnh`, `Tướng`, `Phụ bản`, `Túi`, `Chiêu mộ`), tô sáng tab hiện tại và chuyển scene qua `SceneTransitionManager`.
- **`SubTabGroupManager.cs` (`74` dòng)**: Chuyển tab phụ giữa các màn cùng cụm (`sumscreen`/`daocuscreen`/`quascreen` hoặc `heroscreen`/`dogiamscreen`).
- **`SharedResourceBarUI.cs` (`61` dòng)**: Tự cập nhật thanh tài nguyên phía trên (`VIP`, `Lực chiến`, `KNB`, `Bạc`, `Thể lực`) mỗi khi `OnDataChanged` kích hoạt.
- **`SceneBackButton.cs` (`35` dòng)**: Nút quay lại scene trước kèm âm thanh click.
- **`PlayerLevelUpPopup.cs` (`763` dòng)**: Popup `DontDestroyOnLoad` (`sortingOrder = 500`) tự lắng nghe `OnPlayerLevelUp`, mở thông báo cấp mới + Thể lực hồi + ô đội hình mở khóa với hiệu ứng nảy (`AnimateOpenRoutine`).

#### Cụm 2 – Tướng, Xếp trận, Nâng cấp & Đồ giám (`6` file)
- **`HeroCardStarOverlay.cs` (`258` dòng)**: Helper dùng chung cho thẻ tướng:
  - `ApplyCardStars`: Vẽ 5 ô sao (vàng/tối).
  - `ApplyTopLeftBadgeLayout`: Căn số cấp vào góc trên-trái của khung thẻ.
  - `BuildDeployedSlotLookup`: Lập `Dictionary<instanceId, slotIndex>` cho các ô đã mở khóa.
  - `BuildSortedOwnedHeroes`: **Sắp xếp tướng đang xuất trận lên đầu** (theo thứ tự ô `1..6`), sau đó tới các tướng khác theo Độ hiếm $\rightarrow$ Cấp $\rightarrow$ Tên.
  - `ApplyDeployedBadge`: Hiển thị nhãn nền xanh viền vàng chữ trắng **"Xuất trận"** (hoặc **`Xuất trận · Ô X`**).
- **`HeroScreenUI.cs` (`257` dòng)**: Hiển thị danh sách tướng sở hữu & chưa sở hữu, dùng `HeroCardStarOverlay` đưa tướng xuất trận lên đầu kèm nhãn `"Xuất trận"`, lọc theo phe và bấm mở `updatehero`.
- **`FormationUI.cs` (`748` dòng)**: Giao diện Xếp Trận 6 ô trên `heroscreen`/`dogiamscreen`, đồng bộ `BuildSortedOwnedHeroes` và hiển thị nhãn `"Xuất trận · Ô X"` trên các tướng đang trong đội hình.
- **`HeroFactionFilterBar.cs` (`264` dòng)**: Thanh lọc 4 biểu tượng phe (*Tất cả / Yêu / Ma / Quỷ*) tự chuẩn hóa layout cho `heroscreen` và `dogiamscreen`.
- **`UpdateHeroUI.cs` (`1.476` dòng)**: Script quản lý màn chi tiết tướng: chuyển tướng trái/phải (`OnPreviousHero`, `OnNextHero`), hiển thị chỉ số & Chiến lực, tăng cấp/đột phá (`OnLevelUpClicked`, `OnBreakthroughClicked`), xem kỹ năng (`OnSkillSlotClicked`, `RefreshSkillSlots`) và **4 ô Trang bị (`OnEquipSlotClicked`, `EnsureEquipPopup`, `PopulateEquipPopup`)**: liệt kê cả trang bị trong túi lẫn trang bị đang nằm trên tướng khác kèm **tên vị tướng đang mặc**, cho phép tháo/chuyển trực tiếp sang tướng hiện tại bằng `EquipItemFromHero`.
- **`DoGiamUI.cs` (`772` dòng)**: Bách khoa toàn thư 13 tướng, xem trước chỉ số/kỹ năng, chiêu mộ từ mảnh và tăng sao ngay trên popup chi tiết.

#### Cụm 3 – Chiêu mộ (Gacha), Cửa hàng & Túi đồ (`8` file)
- **`SummonSceneUI.cs` (`675` dòng)**: Điều khiển quay x1 / x10, đếm Pity `30` lượt SSR, dựng bảng thẻ kết quả và điều khiển coroutine `PlaySummonChoreography` khớp đường bao `sumcard.WAV` (`3.74s` tụ linh, chạm cắt pha tụ linh sau `0.22s` nhảy tới `3.68s`, flash nổ `0.32s`).
- **`SummonVortexAnimator.cs` (`315` dòng)**: Sinh sprite xoáy năng lượng & ánh sáng tâm bằng code để quay vòng xoáy triệu hồi giữa hai tay nhân vật (`TriggerCharge`, `TriggerBurst`).
- **`DaoCuShopUI.cs` (`309` dòng)** & **`ShopItemCardUI.cs` (`381` dòng)**: Cửa hàng Đạo Cụ nạp từ `ShopCatalogSO.itemOffers`, hiển thị giá bậc thang hiện tại và hiệu ứng nảy khi mua.
- **`QuaShopUI.cs` (`307` dòng)** & **`PackKnbCardUI.cs` (`243` dòng)**: Cửa hàng Quà nạp 7 gói KNB giả lập từ `ShopCatalogSO.kbnPacks`.
- **`BagUI.cs` (`459` dòng)** & **`BagFilterTabUI.cs` (`58` dòng)**: Túi đồ phân 3 tab (`Tất cả / Vật phẩm / Nguyên liệu`), sắp xếp ưu tiên vé quay/đan/đá rồi tới các vật phẩm khác (`GetSortOrder`), chiều cao mỗi hàng `184f`, chữ lớn rõ nét (`NameText 26–40`, `DescText 20–29`, nút `20–30`), phân màu tiêu đề theo độ hiếm (`GetItemTitleColor`, `outlineWidth = 0f`), hiển thị dòng **"Đang mặc: ..."** màu xanh lục đậm (`#0E6B38`) trên trang bị và hỗ trợ mở rương / dùng vật phẩm tiêu hao.

#### Cụm 4 – Chiến dịch & Chiến đấu (`4` file)
- **`PhuBanManager.cs` (`568` dòng)**: Quản lý bản đồ 10 Hồi trên `phubanscreen`, khóa các Hồi chưa mở, vẽ các chấm cong Bézier nối giữa các đảo (`BuildAllDottedPaths`), phát hiệu ứng mở khóa Hồi mới (`PlayUnlockSequence`), và **`TrimScrollContentToActiveChapters()`** cắt phần trống của 5 đảo ẩn `11..15` phía trên đồng thời đặt `Clamped` để lướt đến Map 10 là dừng lại.
- **`StageSelectManager.cs` (`390` dòng)**: Màn `MHoi1` hiển thị 10 ải trong Hồi, khóa ải chưa tới, hiển thị sao, kiểm tra đội hình trước khi vào trận (`EnsureFormationAlertPopup`) và quét nhanh ải đã 3★.
- **`StageChestUI.cs` (`497` dòng)**: Thanh sao Hồi (`0..30`) và 3 Rương mốc `10 / 20 / 30` sao kèm popup xem/nhận thưởng.
- **`CombatSceneUI.cs` (`275` dòng)**: HUD `UICombat` xử lý `OpenPause`/`ClosePause` (`Time.timeScale = 0f`), `ToggleSpeed` (`1x/2x`), `OnSkipClicked`, mở `ResultPopup` và phát kèn thắng/thua sau khi dừng nhạc nền trận đấu.

#### Cụm 5 – Responsive Portrait & Hiệu ứng nền (`8` file)
- **`ResponsiveCanvasScaler.cs` (`63` dòng)**: `[ExecuteAlways]` tự chỉnh `matchWidthOrHeight` (`0` cho màn hẹp hơn `1080/1920`, `1` cho tablet rộng hơn) để giao diện không bị cắt mép.
- **`SafeAreaFitter.cs` (`65` dòng)**: `[ExecuteAlways]` co neo vào `Screen.safeArea` tránh tai thỏ/camera đục lỗ.
- **`AmbientBackgroundDrift.cs` (`37` dòng)**, **`AmbientPulseGlow.cs` (`63` dòng)**, **`FloatingFlame.cs` (`74` dòng)**, **`RuneGlowPulse.cs` (`80` dòng)**, **`ScrollingMistLayer.cs` (`66` dòng)**, **`SpiritEmberSpawner.cs` (`148` dòng)**: 6 hiệu ứng chuyển động nền 2D nhẹ nhàng cho sảnh và màn loading.

---

### 3.6. Nhóm `Audio/` & Root (`5` file – `476` dòng + `AudioManager.cs` `187` dòng = `663` dòng)

```mermaid
flowchart LR
    EV["Sự kiện Game (Chạm UI / Đổi Scene / Mua đồ / Gacha / Combat)"]
    AM["AudioManager (DontDestroyOnLoad, AutoBootstrap)\nPlayerPrefs: BGM_VOLUME=0.62f & SFX_VOLUME=1.0f"]
    BGM["BgmAudioPlayer\n1 AudioSource (loop=true)"]
    SFX["SfxAudioPlayer\n1 AudioSource (PlayOneShot)"]
    TAP["GlobalTapSound\nInputSystem + RaycastAll"]
    SUM["SummonAudioController\n1 AudioSource riêng (Tua 3.68s / Stop)"]
    CMB["CombatAudioController\n1 AudioSource riêng (Sync Time.timeScale)"]
    OUT["AudioListener -> Loa thiết bị"]

    EV --> AM
    AM --> BGM
    AM --> SFX
    EV --> TAP
    TAP -.->|Đọc SfxVolume & HasPersistentAudioSourceListener| AM
    EV --> SUM
    SUM -.->|Đọc SfxVolume| AM
    EV --> CMB
    CMB -.->|Đọc SfxVolume| AM
    BGM --> OUT
    SFX --> OUT
    TAP --> OUT
    SUM --> OUT
    CMB --> OUT
```

1. **`BgmAudioPlayer.cs` (`160` dòng)**: Lắng nghe `SceneManager.sceneLoaded`; nhận diện `musicbg` (`nhac-nen.ogg` ở 11 scene ngoài trận) và `MusicCb` (`musicbgcb.WAV`, `205,22s` ở `UICombat`), đọc clip từ `src.clip` hoặc `src.resource`, tắt `AudioSource` cục bộ trên scene để chống hát chồng, và giữ nguyên bài đang phát khi chuyển giữa các scene sảnh.
2. **`SfxAudioPlayer.cs` (`55` dòng)**: Dùng `PlayOneShot` phát chồng nhiều hiệu ứng ngắn (`click-sound.wav` `0,14s`, `shop_buy_sfx.wav` `1,10s`, `uplv(1).WAV` `1,23s`, `stage_win_fanfare.wav` `2,41s`, `stage_lose_sound.wav` `2,81s`).
3. **`GlobalTapSound.cs` (`112` dòng)**: Bắt `Pointer.current.press.wasPressedThisFrame`, dùng `RaycastHits` tĩnh (zero GC Alloc) kiểm tra nút bấm dưới con trỏ; nếu nút đã gắn sẵn `AudioSource` trong `Button.onClick` thì tự nhường, kết hợp `AudioManager.ShouldPlayUiClickInCode` để chống kêu đúp 3 tầng.
4. **`SummonAudioController.cs` (`64` dòng)**: Phát `sumcard.WAV` (`6,15s`), tua tới `SkipDropOffsetSeconds = 3.68f` khi người chơi cắt pha tụ linh hoặc gọi `StopSummon()` khi đóng/bật *Bỏ qua*.
5. **`CombatAudioController.cs` (`85` dòng)**: Phát `sfxcombat.WAV` (cắt `0,28s` đầu cho khớp đòn) và `sfxcbrage.WAV` (`volumeScale = 0.42f`); trong `Update()` tự `Pause()`/`UnPause()` khi tạm dừng và đồng bộ `pitch = Mathf.Clamp(Time.timeScale, 0.5f, 2f)` khi bật `1x/2x`.

---

### 3.7. Nhóm `Editor/` (`GameDataGenerator.cs` – `1.075` dòng)

Cung cấp **8 lệnh Menu (`Tools/Game Data/...`)** tự động sinh và đồng bộ toàn bộ 59 `.asset` vào `GameDatabase.asset` kèm map Sprite từ `Assets/AssetChuan/`:
1. `Generate All Data Assets`
2. `Sync Summon Pool From Hero Assets`
3. `Sync Combat Skills (Safe - Keeps Rarities)`
4. `Regenerate 10 Campaign Maps Only`
5. `Sync Campaign Rewards & Stars (Safe)`
6. `Sync Rarity, Monster & Boss Stats (Safe)`
7. `Sync Part 2 (Rarity & Upgrade Configs)`
8. `Sync Part 3 (Fragments & Chests)`

---

## 4. Danh sách 12 Scene build & Thiết lập màn hình

Thứ tự trong `ProjectSettings/EditorBuildSettings.asset`:
`0. loadingscene` $\rightarrow$ `1. mainscreen` $\rightarrow$ `2. heroscreen` $\rightarrow$ `3. updatehero` $\rightarrow$ `4. dogiamscreen` $\rightarrow$ `5. sumscreen` $\rightarrow$ `6. daocuscreen` $\rightarrow$ `7. quascreen` $\rightarrow$ `8. bagscreen` $\rightarrow$ `9. phubanscreen` $\rightarrow$ `10. MHoi1` $\rightarrow$ `11. UICombat`.

*(Tại `UICombat.unity`, `pausebg` đã được neo về góc trên-trái `(0, 1)` giống `PauseButton` để không bị lệch vị trí khi chạy trên màn hình Tablet rộng.)*

---

## 5. Lưu trữ dữ liệu, Bảo toàn GitHub & Mẹo vận hành

1. **`ScriptableObject` trên GitHub**: Project bật `m_SerializationMode: 2` (**Force Text**), toàn bộ 59 `.asset` và 59 `.meta` đã được lưu thành văn bản trong `Assets/Resources/Data/`. Khi clone repo về máy khác bằng đúng Unity `6000.3.13f1`, toàn bộ dữ liệu và ảnh/âm thanh tự khớp **100%** (**không được xóa file `.meta`**).
2. **Dữ liệu save người chơi (`player_data.json`)**: Game chỉ đọc/ghi tại `Application.persistentDataPath/player_data.json` và `PlayerPrefs`. Nếu thấy `player_data.json` ở thư mục gốc dự án thì xóa an toàn và đưa vào `.gitignore` cùng `Library/`, `Temp/`, `Logs/`, `.vscode/`, `Directory.Build.targets`, `GameCki.slnx`.
3. **Reload scene khi sửa từ bên ngoài Unity**: Nếu Unity Editor đang mở `loadingscene.unity` hoặc `UICombat.unity` và báo thay đổi trên ổ đĩa, nhấn **Reload** để cập nhật.
