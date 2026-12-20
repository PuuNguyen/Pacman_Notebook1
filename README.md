# Pac-Man Arcade

Đồ án game **Pac-Man Arcade** 2D được xây dựng bằng **C# (.NET 10) và Windows Forms**, mang phong cách retro arcade với 4 bản đồ thử thách, 3 chế độ chơi, hệ thống tài khoản cục bộ (LiteDB) và hiệu ứng âm thanh 8-bit tự tổng hợp trong bộ nhớ.

---

## Thông tin đồ án

- **Tên đồ án:** Pac-Man Arcade
- **Môn học:** Lập trình Trực quan (LTTQ)
- **Nền tảng:** Windows (Desktop App)
- **Công nghệ sử dụng:**
  - **C# / .NET 10 (`net10.0-windows`)** — Windows Forms & GDI+
  - **LiteDB (`5.0.21`)** — cơ sở dữ liệu nhúng (không cần cài SQL Server)
  - **SoundManager (`System.Media.SoundPlayer`)** — tự tổng hợp hiệu ứng âm thanh 8-bit PCM `.wav` trực tiếp trong RAM
  - **Font pixel:** `Pix32.ttf` & `VT323-Regular.ttf` (hỗ trợ đầy đủ tiếng Việt)
- **Link GitHub:** https://github.com/PuuNguyen/Pacman_Notebook1

---

## Giới thiệu nhóm (Nhóm 12)

| STT | MSSV | Họ và tên | GitHub | Vai trò |
|-----|------|-----------|--------|---------|
| 1 | `25521771` | Nguyễn Đức Thịnh | `homoNDT` | Hệ thống va chạm (`CollisionSystem`), chế độ Fog of War & viên sáng `S` (Map 3), hiệu ứng chết, HUD điểm/mạng, font pixel & bảng kết thúc thắng/thua (`Play Again`) |
| 2 | `25521680` | Nguyễn Văn Việt Thắng | `VIETTHANG1307` | Thiết kế UI (`LoginForm`, `MapBrowserForm`, `MapViewForm`), hệ thống âm thanh 8-bit (`SoundManager`), chuyển đổi database sang LiteDB, thiết kế & cân bằng map/tốc độ, tối ưu Fog of War & sửa lỗi gameplay |
| 3 | `25521660` | Châu Ngọc Thái | `Ancomvoisuachua` | Di chuyển `Player`/`Ghost` & xoay hướng sprite, AI di chuyển ma (`GhostStrategyFactory`, BFS/DFS/Hybrid, Ambush/Dijkstra), chế độ Boss & Rage Mode (Map 4), asset nhân vật |
| 4 | `25521431` | Nguyễn Trần Bảo Phúc | `PuuNguyen` | Quản lý repo & tích hợp nhánh, màn chọn map (`MapBrowserForm`), tích hợp 3 chế độ chơi (`1 Người`, `2 Người`, `Người vs Máy`), nền tảng `Provider` & hệ thống tài khoản/điểm cao |

---

## Tính năng chính

### 4 bản đồ (`15 × 23`, đối xứng, không ngõ cụt)
- **Map 1 – Classic Arcade Loops:** Mê cung nhiều vòng lặp thoát hiểm và ngã 3/ngã 4 để lừa ma.
- **Map 2 – Timed Challenge (60s):** Chế độ chạy đua thời gian, điểm coin giảm dần và ma tăng tốc cuối màn theo cơ chế *Cruise Elroy* (`80% → 105%` tốc độ người chơi).
- **Map 3 – Fog of War:** Ghi nhớ bản đồ trong `4s` đầu, sau đó sương mù khép lại bằng alpha mask mượt (2 vòng sáng hòa liền mạch ở chế độ 2 người). Ăn viên sáng **`S`** để mở rộng vùng nhìn có cộng dồn combo.
- **Map 4 – Boss & Minions:** Đối đầu Boss (di chuyển kiểu phục kích Dijkstra/BFS) cùng 3 minion trắng tự hồi sinh sau `5s`, và quả táo **`A`** kích hoạt **Rage Mode** (`10s`) để ăn/stun ma.

### 3 chế độ chơi
- **1 NGƯỜI** — chơi đơn chinh phục kỷ lục từng màn.
- **2 NGƯỜI** — 2 người chơi cùng máy (`WASD` và phím mũi tên).
- **NGƯỜI VS MÁY** — đấu điểm với bot AI tự tìm coin bằng BFS.

### Tài khoản & Âm thanh
- **Đăng nhập / Tạo tài khoản / Quên mật khẩu** ngay trên `LoginForm` (băm mật khẩu bằng PBKDF2 SHA-256 + salt ngẫu nhiên).
- **Lưu điểm cao (`Best Score`) tự động** theo từng tài khoản và từng map tại `%LOCALAPPDATA%\PacMan\pacman.db` (tự tạo file DB khi chạy lần đầu, **không cần cài hay cấu hình server**).
- **Âm thanh retro 8-bit** đầy đủ cho menu/click, bắt đầu màn, ăn coin, ăn táo/viên sáng, ăn ma, mất mạng, thắng và thua — không cần tải thêm file âm thanh ngoài.

---

## Hướng dẫn cài đặt và chạy

### Yêu cầu môi trường
- **Hệ điều hành:** Windows 10 / 11
- **.NET SDK:** .NET 10.0 SDK (kiểm tra bằng `dotnet --version`)
- **IDE (khuyến nghị):** Visual Studio 2022 / mới hơn (workload **.NET desktop development**)

### Bước 1: Clone dự án
```bash
git clone https://github.com/PuuNguyen/Pacman_Notebook1.git
cd Pacman_Notebook1
```

### Bước 2: Chạy dự án

**Cách 1 – Bằng Visual Studio:**
1. Mở solution `PacMan/PacMan.slnx` (hoặc file `PacMan/PacMan/PacMan.csproj`).
2. Chờ Visual Studio tự restore NuGet package (`LiteDB`).
3. Nhấn **`F5`** để build và chạy game.

**Cách 2 – Bằng dòng lệnh (.NET CLI):**
```bash
dotnet restore PacMan/PacMan/PacMan.csproj
dotnet run --project PacMan/PacMan/PacMan.csproj
```

---

## Điều khiển

| Hành động | Phím bấm |
|-----------|----------|
| Di chuyển (1 Người / Người 1) | `W` `A` `S` `D` *(hoặc `↑` `↓` `←` `→` khi chơi 1 người / đấu máy)* |
| Di chuyển (Người 2) | `↑` `↓` `←` `→` |
| Chọn map nhanh ở màn `SELECT MAP` | `↑` `↓` `←` `→`, `Enter` để chơi, `Esc` để quay lại |
| Bật / Tắt âm thanh (SFX) | `M` *(hoặc click nút `SFX: ON/OFF`)* |

---

## Cấu trúc dự án

```text
Pacman_Notebook1/
├── README.md
└── PacMan/
    └── PacMan/
        ├── Program.cs                  # Điểm khởi chạy ứng dụng
        ├── LoginForm.cs                # Đăng nhập / Tạo tài khoản / Quên mật khẩu + Preview map
        ├── MapBrowserForm.cs           # Màn chọn map (SELECT MAP), chế độ chơi & Best Score
        ├── MapViewForm.cs              # Màn chơi chính, HUD, thanh Rage & bảng Win/Game Over
        ├── Provider.cs                 # Tầng truy xuất dữ liệu LiteDB (accounts, highscores)
        ├── AccountStore.cs             # Xử lý đăng ký, xác thực & đặt lại mật khẩu (PBKDF2)
        ├── GameFont.cs                 # Nạp font pixel Pix32 & VT323 (tiếng Việt)
        ├── Asset/Fonts/                # File font pixel đi kèm
        ├── Maps/                       # Map1.txt – Map4.txt (15 × 23)
        ├── Core/                       # GameLoop, InputManager, SoundManager
        ├── Entities/                   # Entities, Player, Ghost, CollisionSystem
        ├── GameModes/                  # FogOfWar, Level4BossMode
        ├── Scenes/                     # IScene, PlayScene
        └── Strategies/                 # AI di chuyển ma (BFS, Dijkstra, Ambush, Random)
```

---

## Lưu ý

- Dữ liệu tài khoản và điểm cao được lưu cục bộ trên máy người chơi tại `%LOCALAPPDATA%\PacMan\pacman.db` (có thể ghi đè đường dẫn bằng biến môi trường `PACMAN_LITEDB_PATH`).
- Khi clone về máy mới, bạn chỉ cần mở project và nhấn `F5`, database sẽ được tự động khởi tạo.
