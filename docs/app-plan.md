# Kế hoạch triển khai app C# (A1–A5)

Tạo 14/12/2026. Bản chi tiết cho từng bước code của app. Google Sheet "Ke_hoạch_Sprint_V3" (tab Sprint) giữ mã việc, ước lượng và tình trạng; file này giữ **đầu vào, đầu ra, hợp đồng dữ liệu và cách nghiệm thu** để bước sau không phải đoán.

Cách làm (chốt 14/12): làm **từng bước**. Mỗi bước xong thì `dotnet build --no-incremental` 0 cảnh báo, `dotnet test` đạt, rồi dừng để bạn thử trên app. Bạn báo đạt mới sang bước sau. Commit chỉ khi bạn yêu cầu.

Luật code: [app/CLAUDE.md](../app/CLAUDE.md). Thiết kế màn hình: canvas artifact "SmartHome S0 – Thiết kế hệ thống" (làm đúng canvas, không tự thêm nút/khung).

---

## 0. Mốc khi lập kế hoạch (14/12/2026)

Bảng dưới ghi trạng thái ngày lập kế hoạch. App hiện đã có kết nối MQTT qua Mosquitto, đồng bộ Blynk qua HTTPS và nhận dạng tiếng Việt offline bằng Zipformer. Xem các mục B14, B20 và B22 để đối chiếu phần triển khai.

| Phần | Tình trạng |
|---|---|
| Shell, menu trái, Resources màu/style | Có. Tên người dùng đang ghi cứng `Truong` |
| Màn Camera (danh sách camera, thêm/sửa/xóa, xem trước) | Có, lưu ở `data/settings.json` |
| Kiosk toàn màn hình, khung đỏ "Unknown" | Có, bạn đã thử webcam 14/12 |
| Tìm mặt `det_500m.onnx` (SCRFD, NMS, 5 điểm mốc, mặt lớn nhất ≥ 80 px) | Có (`PhatHienMatService`, `GiaiMaScrfd`) |
| Embedding `w600k_mbf.onnx`, căn mặt 112×112 | **Chưa** |
| SQLite, Đăng nhập, phân quyền | **Chưa** (gói EF Core đã cài) |
| MQTT, bộ điều phối, Cửa, Thiết bị, Giọng nói, Blynk | **Chưa** (thư mục rỗng) |

---

## 1. Hợp đồng chung (mọi bước dùng đúng các tên này)

### 1.1 Thư mục dữ liệu
Gốc `data/` lấy từ `appsettings.json` → `DuLieu:ThuMucGoc` (đổi được ở Cài đặt, A4-05).

| Đường dẫn | Nội dung |
|---|---|
| `data/smarthome.db` | SQLite |
| `data/settings.json` | Danh sách camera (đã có, giữ nguyên) |
| `data/faces/<ten_dang_nhap>/01.jpg … 03.jpg` | Ảnh mặt đăng ký, đã cắt quanh mặt (không phải cả khung) |
| `data/strangers/yyyy-MM-dd/HHmmss_fff.jpg` | Ảnh người lạ, cả khung hình |
| `data/logs/` | Log (đã có) |

### 1.2 Bảng SQLite (EF Core, tên bảng/cột snake_case như đặc tả §7)

Tạo bằng `EnsureCreated()` lúc khởi động (đồ án, không dùng migration). Thời gian lưu **giờ địa phương** kiểu `DateTime`.

| Bảng | Cột (kiểu C#) | Ghi chú |
|---|---|---|
| `nguoi_dung` | `Id int`, `TenDangNhap string` (unique, `^[a-z0-9_]{3,24}$`), `MatKhauBam string`, `HoTen string`, `VaiTro VaiTro`, `DuocMoCua bool`, `DangHoatDong bool`, `NgayTao DateTime` | `MatKhauBam` dạng `pbkdf2$<vòng>$<salt b64>$<hash b64>`; SHA256, 100 000 vòng, salt 16 byte, hash 32 byte |
| `khuon_mat` | `Id`, `NguoiDungId` (FK, xóa người thì xóa mặt), `ThuTu int` (1–3), `Embedding byte[]` (512 float32 = 2048 byte, đã chuẩn hóa L2), `AnhMau string` (đường dẫn tương đối từ `data/`), `NgayTao` | Unique (`NguoiDungId`, `ThuTu`) |
| `log_ra_vao` | `Id`, `ThoiGian`, `NguoiDungId int?` (null = người lạ), `CachMo CachMo`, `KetQua KetQuaRaVao`, `DoGiong double?`, `Anh string?` | |
| `nhat_ky_lenh` | `Id`, `MaLenh string` (`L-0001`), `ThoiGianGui DateTime`, `ThoiGianPhanHoi DateTime?`, `ThoiGianMs int?`, `NguoiDungId int?`, `Nguon NguonLenh`, `ThietBi ThietBi`, `Lenh string` (`ON`/`OFF`/`OPEN`), `KetQua KetQuaLenh`, `LyDo string?` | `ThoiGianMs` = phản hồi − gửi, số liệu cho báo cáo |
| `canh_bao` | `Id`, `ThoiGian`, `Loai LoaiCanhBao`, `NoiDung string`, `Anh string?`, `DaXem bool` | |
| `cam_bien` | `Id`, `ThoiGian`, `NhietDo double`, `DoAm double`, `Gas int`, `TrangThaiGas string` | Lưu 1 bản/phút |
| `cai_dat` | `Khoa string` (PK), `GiaTri string` | Cấu hình đang dùng xem mục 1.4 |

Enum (lưu dạng chuỗi bằng `HasConversion<string>()`, đặt ở `Models/`):

| Enum | Giá trị |
|---|---|
| `VaiTro` | `Admin`, `ThanhVien`, `Khach` |
| `CachMo` | `Face`, `Fingerprint`, `Pin`, `App`, `Remote` |
| `KetQuaRaVao` | `Mo`, `TuChoi` |
| `NguonLenh` | `Face`, `Voice`, `Button`, `Remote` |
| `ThietBi` | `DenPhongKhach`, `DenPhongNgu`, `DenHanhLang`, `Quat`, `Cua` |
| `KetQuaLenh` | `Ok`, `Chan`, `Loi`, `KhongPhanHoi` |
| `LoaiCanhBao` | `Gas`, `DotNhap`, `NguoiLa`, `Offline` |

### 1.3 Nhận diện
- Embedding: `float[512]` đã chuẩn hóa L2. Độ giống = tích vô hướng (cosine), khoảng −1…1, hiển thị `%` = `round(max(0, giong) * 100)`.
- So một mặt với **mọi embedding** của mọi người đang hoạt động; điểm của một người = max trên 1–3 ảnh của họ.
- Khớp khi điểm cao nhất ≥ `NhanDien:Nguong` (mặc định 0,45).
- Chốt người: `SoKhungLienTiep` (3) khung **liên tiếp** cùng `NguoiDungId` khớp. Một khung không khớp / khác người / không có mặt → đếm lại từ 0.
- Người lạ: Unknown liên tục ≥ `NguoiLaGiay` (5 s, theo đặc tả 4.2) → chụp 1 ảnh, tạo cảnh báo, ghi `log_ra_vao`. Sau đó chờ `ChoGiay` (10 s) mới chụp lần nữa.
- Khung trên Kiosk/Camera chỉ 2 loại: **xanh** "Tên · %" khi khớp, **đỏ** "Unknown" khi không khớp. Không có khung "Người lạ" riêng.

### 1.4 Cài đặt
App đọc địa chỉ và cổng Mosquitto từ `Mqtt:BrokerIp` và `Mqtt:Port` trong `appsettings.json`. Màn Kết nối hiển thị địa chỉ này. Các tham số đã chỉnh trong app, danh sách camera và token Blynk lưu trong `data/settings.json` (hoặc thư mục dữ liệu đã cấu hình). Token Blynk được mã hóa bằng DPAPI. ESP32 lưu PIN cửa trong `Preferences`.

### 1.5 MQTT (theo firmware V3.0-S6c, file `.ino` là chuẩn)

| Topic | Chiều | Payload |
|---|---|---|
| `home/esp32/status` | ESP32 → app, retained | `online` / `offline` (Last Will) |
| `home/den/{phongkhach,phongngu,hanhlang}/set` | app → ESP32 | `ON` / `OFF` |
| `home/den/{…}/state`, `home/quat/state` | ESP32 → app, retained | `ON` / `OFF` |
| `home/quat/set` | app → ESP32 | `ON` / `OFF` |
| `home/moitruong` | ESP32 → app, retained, mỗi 5 s | `{"t":28.5,"h":70,"gas":900,"gas_state":"AN_TOAN"}`. App dùng bản tin nhận trực tiếp để cập nhật số đo mới nhất |
| `home/cua/set` | app → ESP32 | `{"cmd":"OPEN","by":"<ten_dang_nhap>","ts":<epoch giây UTC>}` (không có PIN) |
| `home/cua/state` | ESP32 → app, retained | `MO` / `DONG` |
| `home/cua/ketqua` | ESP32 → app | `{"by":"..","kq":"OK|TRE|KHOA_TAM|DANG_MO|CHUA_CO_GIO|THIEU_TS|LENH_SAI"}` |
| `home/cua/pin/set` | app → ESP32 | `{"loai":"CUA","old":"..","new":"..","by":"..","ts":..}` |
| `home/cua/pin/ketqua` | ESP32 → app | `{"by":"..","loai":"..","kq":"OK|SAI_PIN_CU|KHOA_TAM|TRE|..."}` |
| `home/cua/pin/sukien` | ESP32 phát | `{"loai":"..","nguon":"KEYPAD"}`. App hiện xử lý phản hồi đổi PIN qua `home/cua/pin/ketqua` |
| `home/canhbao` | ESP32 → app, không retained | `{"type":"GAS"|"DOT_NHAP","ts":...}`. App dùng `DOT_NHAP` từ topic này và theo dõi gas từ `home/moitruong` |

Mỗi lệnh thiết bị: app chờ `state`/`ketqua` tối đa **3 s**; quá thì `KetQua = KhongPhanHoi`.

### 1.6 Phân quyền (đặc tả §2)

| Việc | Admin | ThanhVien | Khach |
|---|---|---|---|
| Đèn phòng khách | Có | Có | Có |
| Đèn PN, đèn HL, quạt | Có | Có | Không |
| Mở cửa từ app (hỏi lại mật khẩu tài khoản) | Có | Có | Không |
| Giọng nói (không bao giờ mở cửa) | Có | Có | Không |
| Cảnh báo | Có | Có | Không |
| Lịch sử | Tất cả | Của mình | Không |
| Thành viên, đăng ký mặt, Kết nối, Cài đặt | Có | Không | Không |

Mở cửa bằng mặt xét `DuocMoCua` của người được nhận ra, không xét vai trò.

---

## 2. Các bước

Ký hiệu: **Vào** = cần có sẵn trước khi làm; **Ra** = file/lớp/hàm/bảng tạo ra (bước sau dựa vào đúng tên này); **Đạt khi** = cách bạn thử; **Test** = test xUnit bắt buộc.

### A1 — Còn lại của khung app

#### B1. SQLite và EF Core (A1-02)
- **Vào:** mục 1.1, 1.2. Gói `Microsoft.EntityFrameworkCore.Sqlite` đã có.
- **Ra:**
  - `Models/` 7 lớp thực thể: `NguoiDung`, `KhuonMat`, `LogRaVao`, `NhatKyLenh`, `CanhBao`, `CamBien`, `CaiDat` + 7 enum ở 1.2.
  - `Services/Data/SmartHomeDbContext.cs`: map tên bảng/cột snake_case, enum thành chuỗi, index unique.
  - `App.xaml.cs`: `AddDbContextFactory<SmartHomeDbContext>` với `Data Source=<data>/smarthome.db`; lúc khởi động gọi `EnsureCreated()` và log `Đã mở CSDL {DuongDan}`.
- **Đạt khi:** chạy app → có `data/smarthome.db`, mở bằng DB Browser thấy đủ 7 bảng đúng tên cột. Xóa file, chạy lại thì tự tạo lại.
- **Test:** tạo DB SQLite trong bộ nhớ, thêm 1 `NguoiDung` + 1 `KhuonMat`, đọc lại đúng; xóa người thì mặt bị xóa theo.
- **Rủi ro:** test kiến trúc cấm `Models/` dùng EF Core → thực thể không gắn attribute EF, cấu hình hết trong `OnModelCreating`.

#### B2. Băm mật khẩu và tài khoản (A1-03 phần service)
- **Vào:** B1.
- **Ra:**
  - `Services/Security/BamMatKhau.cs` (static): `string Bam(string matKhau)`, `bool Dung(string matKhau, string chuoiBam)` (so bằng `CryptographicOperations.FixedTimeEquals`).
  - `Services/Interfaces/ITaiKhoanService.cs` + `Services/Data/TaiKhoanService.cs`:
    - `Task<bool> CoAdminAsync()`
    - `Task<KetQuaTaoTaiKhoan> TaoAsync(ThongTinTaiKhoan tt)` (kiểm tên `^[a-z0-9_]{3,24}$`, trùng tên, mật khẩu ≥ 6 ký tự)
    - `Task<NguoiDungPhien?> DangNhapAsync(string ten, string matKhau)` (null khi sai hoặc bị khóa)
    - `Task<bool> KiemTraMatKhauAsync(int nguoiDungId, string matKhau)` (dùng ở B13 mở cửa)
  - `Models/NguoiDungPhien.cs`: `record NguoiDungPhien(int Id, string TenDangNhap, string HoTen, VaiTro VaiTro)`.
  - `Services/Interfaces/IPhienDangNhap.cs` (Singleton): `NguoiDungPhien? HienTai`, `void Dat(NguoiDungPhien?)`, sự kiện `ThayDoi`.
- **Đạt khi:** chỉ có test (chưa có giao diện).
- **Test:** băm rồi kiểm đúng/sai; hai lần băm cùng mật khẩu ra chuỗi khác nhau; tên `Truong` (chữ hoa) bị từ chối; đăng nhập sai không ném exception; tài khoản `DangHoatDong=false` không đăng nhập được.
- **Log:** `Đăng nhập {TenDangNhap} thành công` / `Đăng nhập {TenDangNhap} thất bại`. Không bao giờ có mật khẩu.

#### B3. Cửa sổ Đăng nhập và tạo Admin đầu tiên (A1-03 phần giao diện)
- **Vào:** B2, canvas DN11 (và màn tạo Admin nếu canvas có; không có thì dùng cùng bố cục DN11, đổi tiêu đề).
- **Ra:** `Views/DangNhapWindow.xaml`, `ViewModels/DangNhapViewModel.cs`. Luồng `App.xaml.cs`: khởi động → nếu `!CoAdminAsync()` hiện chế độ "Tạo tài khoản Admin" → đăng nhập → `IPhienDangNhap.Dat(...)` → mở `ShellWindow`, đóng cửa sổ đăng nhập. Đăng xuất từ Shell → về cửa sổ đăng nhập.
- **Đạt khi:** DB trống → tạo Admin `truong` → vào Shell thấy tên thật. Sai mật khẩu → dòng báo đỏ "Sai tên đăng nhập hoặc mật khẩu". Tắt app mở lại → vào thẳng màn đăng nhập.
- **Test:** không (giao diện); logic đã test ở B2.

#### B4. Shell theo vai trò (A1-04)
- **Vào:** B3, bảng 1.6.
- **Ra:** `Services/Security/PhanQuyen.cs` (static, thuần): `bool ThayMenu(VaiTro, string maTrang)`, `bool DuocDieuKhien(VaiTro, ThietBi)`, `bool DuocMoCuaTuApp(VaiTro)`, `bool XemLichSuTatCa(VaiTro)`. `ShellViewModel` bỏ tên ghi cứng, lấy từ `IPhienDangNhap`, chỉ dựng mục menu mà vai trò thấy. Thanh online/offline ESP32 để chữ "Chưa kết nối" (nối thật ở B14).
- **Đạt khi:** tạo 3 tài khoản 3 vai trò, đăng nhập lần lượt: Admin thấy đủ; Thành viên không thấy Thành viên/Kết nối/Cài đặt; Khách chỉ thấy Tổng quan và Thiết bị.
- **Test:** `PhanQuyen` đủ các ô của bảng 1.6.

#### B5. Embedding và so khớp (A1-08)
- **Vào:** `MatPhatHien.DiemMoc` (5 điểm), `w600k_mbf.onnx`.
- **Ra:**
  - `Services/Vision/CanMat.cs`: căn 5 điểm mốc về mẫu ArcFace 112×112 (similarity transform, `Cv2.EstimateAffinePartial2D` + `WarpAffine`).
  - `Services/Interfaces/IEmbeddingService.cs` + `Services/Vision/EmbeddingService.cs`: `bool SanSang`, `float[] Lay(KhungHinh khung, MatPhatHien mat)` → 512 số đã chuẩn hóa L2. Đầu vào model: RGB, `(px − 127.5) / 127.5`, NCHW.
  - `Services/Vision/SoKhop.cs` (static, thuần): `float DoGiong(float[] a, float[] b)`, `KetQuaSoKhop TimNguoiGiongNhat(float[] e, IReadOnlyList<MauKhuonMat> mau, double nguong)`.
  - `Models/MauKhuonMat.cs`: `record MauKhuonMat(int NguoiDungId, string TenDangNhap, bool DuocMoCua, float[] Embedding)`.
  - `Models/KetQuaSoKhop.cs`: `record KetQuaSoKhop(int? NguoiDungId, string? TenDangNhap, float DoGiong, bool Khop)`.
  - `KetQuaNhanDien` thêm `float[]? Embedding` (không log).
- **Đạt khi:** màn Camera (tạm, dòng Debug log) in độ giống giữa khung hiện tại và khung chụp trước đó: cùng bạn ≥ 0,5, so với ảnh người khác (mở file ảnh thử) < 0,3.
- **Test:** `DoGiong` của vector với chính nó = 1; hai vector trực giao = 0; `TimNguoiGiongNhat` lấy max trên nhiều ảnh của một người; dưới ngưỡng → `Khop=false`.
- **Rủi ro:** căn sai thì điểm thấp mọi người; kiểm bằng cách lưu ảnh 112×112 ra `data/debug/` một lần để nhìn.

#### B6. Các trang khung dữ liệu giả (A1-05)
- **Vào:** canvas Tổng quan, Thiết bị, Cửa, Lịch sử, Cài đặt.
- **Ra:** 4–5 Page + ViewModel với dữ liệu cứng, thay `ChuaLam`. Đánh dấu `// MOCKUP` ở chỗ dữ liệu giả.
- **Đạt khi:** chuyển trang được, bố cục khớp canvas.
- **Ghi chú:** có thể làm sau B9 nếu muốn ưu tiên nhận diện; không chặn bước nào.

### A2 — Thành viên và nhận diện

#### B7. Màn Thành viên (A2-01)
- **Vào:** B2, B4, canvas TV10–TV45.
- **Ra:** `ITaiKhoanService` thêm `DanhSachAsync()`, `SuaAsync(...)` (không đổi `TenDangNhap`), `DatHoatDongAsync(id, bool)`, `XoaAsync(id)` (xóa cả thư mục `data/faces/<ten>/`). `Views/Pages/ThanhVienPage.xaml` + hộp thoại Thêm/Sửa theo canvas. Không cho xóa/khóa/hạ vai trò Admin cuối cùng.
- **Đạt khi:** Admin thêm, sửa họ tên/vai trò/`DuocMoCua`, khóa, xóa; ô tên đăng nhập khóa khi sửa; Thành viên và Khách không thấy menu này.
- **Test:** không cho xóa Admin cuối cùng; sửa không đổi được tên đăng nhập.

#### B8. Đăng ký khuôn mặt 1–3 ảnh (A2-02)
- **Vào:** B5, B7, camera chính đang chạy.
- **Ra:**
  - `Services/Interfaces/IKhuonMatService.cs` + `Services/Data/KhuonMatService.cs`:
    - `Task<KetQuaDangKyMat> LuuAsync(int nguoiDungId, int thuTu, KhungHinh khung, MatPhatHien mat, float[] embedding)` → ghi ảnh cắt quanh mặt (lề 30 %) vào `data/faces/<ten>/0{thuTu}.jpg`, upsert `khuon_mat`.
    - `Task XoaAsync(int nguoiDungId, int thuTu)`.
    - `Task<IReadOnlyList<MauKhuonMat>> LayMauAsync()` (chỉ người `DangHoatDong`).
    - Sự kiện `MauThayDoi` để B9 nạp lại bộ nhớ.
  - Kiểm tra trước khi lưu (trả `KetQuaDangKyMat`, không ném): đúng 1 mặt; `CanhNho ≥ 120 px`; `DoTinCay ≥ 0,6`; ảnh không mờ (phương sai Laplacian ≥ 60). Mã lỗi: `KhongCoMat`, `NhieuMat`, `MatNho`, `Mo`.
  - Hộp thoại đăng ký theo canvas: xem trước camera, nút Chụp cho ô 1/2/3, hiện ảnh đã chụp, lý do từ chối.
- **Đạt khi:** chụp 1 ảnh → Kiosk nhận ra ngay (B9) không cần khởi động lại. Hai người cùng khung → báo "Chỉ được một người trong khung". Đứng xa → "Lại gần camera hơn".
- **Test:** `LuuAsync` lần 2 cùng `thuTu` thì ghi đè, không thêm dòng.

#### B9. Nhận diện liên tục và chốt 3 khung (A2-03)
- **Vào:** B5, B8, mục 1.3.
- **Ra:**
  - `NhanDienService`: sau khi tìm mặt chính, gọi `IEmbeddingService.Lay`, so với bộ mẫu trong RAM (nạp lúc khởi động và khi `MauThayDoi`). `KetQuaNhanDien` thêm `KetQuaSoKhop? SoKhop`.
  - `Services/Vision/BoChotNguoi.cs` (thuần, không phụ thuộc camera): `KetQuaChot? Them(KetQuaSoKhop? soKhop, DateTime luc)` → trả `NguoiQuen(id, ten, duocMoCua, doGiong)` khi đủ `SoKhungLienTiep`, trả `NguoiLa` khi Unknown liên tục ≥ `NguoiLaGiay`; sau khi trả thì nghỉ `ChoGiay` cho cùng loại.
  - `INhanDienService` thêm sự kiện `DaChot` (`KetQuaChot`).
  - Kiosk: khung xanh "Tên · %" khi `SoKhop.Khop`, đỏ "Unknown" khi không.
- **Đạt khi:** bạn đứng trước camera → khung xanh tên bạn; log `Nhận ra {TenDangNhap} sau {SoKhung} khung, độ giống {DoGiong}`. Người chưa đăng ký → khung đỏ.
- **Test (bắt buộc):** 2 khung khớp + 1 khung không → chưa chốt; 3 khung cùng người → chốt; A, A, B → chưa chốt; Unknown 4,9 s → chưa, 5 s → `NguoiLa`; chốt xong trong 10 s không chốt lại.

#### B10. Người lạ: ảnh, cảnh báo, lịch sử (A2-04)
- **Vào:** B9 sự kiện `DaChot` loại `NguoiLa`.
- **Ra:**
  - `Services/Interfaces/ICanhBaoService.cs` + `Services/Data/CanhBaoService.cs`: `Task TaoAsync(LoaiCanhBao, string noiDung, string? anh)`, sự kiện `CoCanhBaoMoi`.
  - `Services/Interfaces/ILichSuRaVaoService.cs` + `Services/Data/LichSuRaVaoService.cs`: `Task GhiAsync(BanGhiRaVao)`.
  - `Services/Vision/XuLyNguoiLa.cs` (Hosted, nghe `DaChot`): lưu ảnh `data/strangers/yyyy-MM-dd/HHmmss_fff.jpg`, tạo `canh_bao` loại `NguoiLa` nội dung "Người lạ trước cửa", ghi `log_ra_vao` (`NguoiDungId=null`, `CachMo=Face`, `KetQua=TuChoi`, `Anh`).
  - Log `[NGUOI_LA]` qua `SuKienLog.NguoiLa`.
- **Đạt khi:** người chưa đăng ký đứng 5 s → có 1 file ảnh, 1 dòng `canh_bao`, 1 dòng `log_ra_vao`; đứng tiếp 10 s → thêm đúng 1 bộ nữa. Không có chữ "Người lạ" trên khung Kiosk.

#### B11. Màn Camera hiện kết quả thật (A2-05)
- **Vào:** B9, canvas CAM21–CAM30.
- **Ra:** ô camera chính hiện khung xanh/đỏ như Kiosk; dòng trạng thái theo canvas; FPS xử lý.
- **Đạt khi:** bố cục khớp canvas, số liệu thật. Phần phụ chưa kịp thì để mockup có ghi chú.

#### B12. Thử và ngưỡng sơ bộ (A2-06)
- **Vào:** B9, ít nhất 3 người đăng ký + 3 người lạ (ảnh/video).
- **Ra:** `test/nhan-dien/` chứa ảnh thử (không commit ảnh mặt người thật nếu bạn không muốn; ghi trong `.gitignore`); nút ẩn hoặc lệnh `--xuat-diem` ghi CSV `nguoi_that, nguoi_doan, do_giong, thoi_gian_ms` để A5 vẽ FAR/FRR. Bảng kết quả trong Sheet tab "Thông số kỹ thuật".
- **Đạt khi:** có ngưỡng sơ bộ ghi vào `appsettings.json` và thời gian xử lý trung bình mỗi khung.

### A3 — MQTT, bộ điều phối, cửa

#### B13. Thử firmware S6b/S6c (A3-01, bạn làm)
- **Vào:** `secrets.h` có `MQTT_BROKER_IP`, Mosquitto chạy trên laptop, MQTT Explorer.
- **Ra:** bảng Đạt/Không đạt trong Sheet: đèn/quạt đổi, `state` retained, Last Will `offline`, lệnh cửa `ts` cũ → `TRE`, đang khóa tạm → `KHOA_TAM`.
- **Chặn:** B14–B17 có thể code trước, nhưng chỉ đánh dấu Done sau khi B13 đạt.

#### B14. MqttService (A3-02)
- **Vào:** mục 1.5, MQTTnet 5.
- **Ra:** `Services/Interfaces/IMqttService.cs` + `Services/Mqtt/MqttService.cs` (Singleton, Hosted, `IAsyncDisposable`):
  - `bool DaKetNoi`, `bool Esp32Online`
  - `Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default)`. App yêu cầu QoS 1, không retained. Kết quả gửi broker và xác nhận từ ESP32 là hai bước riêng.
  - Sự kiện `TrangThaiDoi`, `CoTrangThaiMoi`, `CoKetQuaCua`, `CoKetQuaPin` và `CoDotNhap`.
  - Tự kết nối lại mỗi 5 s; log lần đầu Warning, sau Debug, khôi phục Information kèm thời gian mất và số lần thử.
  - `Services/Mqtt/MqttPayload.cs`: đọc/ghi JSON `moitruong`, `cua/set`, `cua/ketqua`.
  - `IMqttService` cung cấp trạng thái đèn, quạt, cửa, môi trường và online. Dùng `TrangThaiTuEsp32` khi cần trạng thái đèn/quạt nhận từ mạch, kể cả khi bật chế độ mô phỏng.
- **Đạt khi:** tắt Mosquitto → app log Warning 1 lần, bật lại → Information. Rút điện ESP32 → Shell hiện Offline trong vòng thời gian keep-alive.
- **Test:** `MqttPayload` đọc đúng/sai định dạng (sai thì trả null, không ném).

#### B15. Bộ điều phối (A3-03)
- **Vào:** B4 (`PhanQuyen`), B14, bảng 1.2 `nhat_ky_lenh`.
- **Ra:** `Services/DieuPhoi/` (không dùng MQTTnet/EF trực tiếp, chỉ qua interface):
  - `Models/YeuCauLenh.cs`: `record YeuCauLenh(NguonLenh Nguon, ThietBi ThietBi, string Lenh, NguoiDungPhien? NguoiDung, string? TenNguoiMoCua)`.
  - `Models/KetQuaDieuPhoi.cs`: `record KetQuaDieuPhoi(string MaLenh, KetQuaLenh KetQua, string? LyDo, int? ThoiGianMs)`.
  - `IDieuPhoiService.GuiAsync(YeuCauLenh)` kiểm theo thứ tự: (1) ESP32 online, (2) quyền (`Button`/`Voice` theo vai trò; `Face` theo `DuocMoCua`; `Remote` cho qua), (3) giọng nói không được mở cửa, (4) khóa liên động: gas khác `AN_TOAN` thì không tắt quạt, (5) tối đa 1 lệnh/giây/thiết bị. Qua hết → sinh `MaLenh`, gửi MQTT, chờ `state`/`ketqua` ≤ 3 s.
  - Ghi `nhat_ky_lenh` cho **mọi** lệnh, kể cả bị chặn (`Chan` + lý do tiếng Việt).
  - `LogContext` `MaLenhHienThi`.
- **Đạt khi:** bằng test và MQTT Explorer.
- **Test (bắt buộc):** Khách bật quạt → `Chan "Khách không được điều khiển quạt"`; Khách đèn PK → gửi; Voice + Cua → `Chan`; gas `CANH_BAO` + tắt quạt → `Chan`; 2 lệnh cùng thiết bị trong 1 s → lệnh 2 `Chan`; không phản hồi 3 s → `KhongPhanHoi`; ESP32 offline → `Chan "Thiết bị offline"`. Dùng MQTT giả trong test.

#### B16. Màn Cửa (A3-04)
- **Vào:** B15, `ITaiKhoanService.KiemTraMatKhauAsync`, canvas màn Cửa.
- **Ra:** `Views/Pages/CuaPage.xaml` + ViewModel: trạng thái cửa thật, nút Mở cửa → hộp thoại hỏi mật khẩu tài khoản → đúng thì `GuiAsync(Button, Cua, "OPEN")`; hiện `kq` dịch tiếng Việt (`KHOA_TAM` → "Cửa đang khóa tạm, thử lại sau"); 10 lượt `log_ra_vao` gần nhất.
- **Đạt khi:** Admin/Thành viên đúng mật khẩu → cửa mở thật; sai mật khẩu → báo, ghi log, không gửi; Khách không thấy nút (hoặc thấy bị chặn theo canvas).

#### B17. Mặt đến mở cửa (A3-05)
- **Vào:** B9 `DaChot` loại `NguoiQuen`, B15.
- **Ra:** `Services/Vision/MoCuaBangMat.cs` (Hosted): `DuocMoCua=true` → `GuiAsync(Face, Cua, "OPEN", tenNguoiMoCua)`, ghi `log_ra_vao` (`Face`, `Mo`/`TuChoi`, `DoGiong`). `DuocMoCua=false` → ghi `TuChoi`, Kiosk hiện thông báo theo canvas K15/K17. `ThoiGianMs` tính từ khung đầu tiên trong 3 khung đến lúc nhận `ketqua OK`.
- **Đạt khi:** bạn đứng trước camera → cửa mở, Kiosk hiện "Chào … – Đã mở cửa", `nhat_ky_lenh` có `ThoiGianMs`. Đứng tiếp → không mở lại trong 10 s.

#### B18. Thử trên mạch (A3-06, bạn làm)
TC-01, TC-02, TC-06, lệnh trễ, khóa tạm. Ghi kết quả vào Sheet tab Testcase.

### A4 — Thiết bị, giọng nói, từ xa, cài đặt

#### B19. Màn Thiết bị và Tổng quan thật (A4-01)
- **Vào:** trạng thái thiết bị từ `IMqttService` (B14) và bộ điều phối (B15).
- **Ra:** thay mockup B6. Ô thiết bị hiện "Đang gửi…" đến khi có `state`; offline thì khóa nút; Khách chỉ bấm được đèn PK. Biểu đồ 24 giờ từ `cam_bien`.
- **Đạt khi:** bấm nút → relay đổi; bấm công tắc chạm trên mạch → app đổi theo.

#### B20. Giọng nói (A4-02)
- **Vào:** micro và Zipformer-vi int8 2025-04-20 qua Sherpa-ONNX. Đặt model trong `app/models/zipformer-vi-2025/`. [Cài đặt giọng nói offline](huong-dan-giong-noi.md)
- **Ra:**
  - `GhiAmService` thu bằng NAudio, 16 kHz mono. Bấm mic hoặc Space để bắt đầu, bấm lại để gửi ngay hoặc để app tự dừng sau khoảng 800 ms im lặng.
  - `ZipformerService` nạp model ở nền và nhận dạng trên CPU. `HieuLenh` phân tích ý định, thiết bị và vị trí, giữ dấu tiếng Việt và hỗ trợ hỏi lại theo ngữ cảnh. Lệnh mở cửa bằng giọng nói trả `TuChoiMoCua`.
  - Màn Giọng nói hiển thị câu nghe được và kết quả. Phản hồi Hoài My phát từ WAV đóng gói cùng app.
  - Log ghi riêng thời gian thu và nhận dạng. Khi đo từ lúc người dùng nói tới lúc relay đổi, cần ghi thêm thời điểm nhận `state` trên mạch thật.
- **Đạt khi:** 4 lệnh: bật/tắt đèn phòng khách, bật/tắt quạt, đúng ≥ 8/10 lần trong phòng yên tĩnh.
- **Test (bắt buộc)**. Kiểm tra câu tự nhiên, lỗi nhận dạng như “bậc đèn phòng khách”, câu phủ định, thiếu thông tin và trả lời theo ngữ cảnh.
- **Cắt nếu trễ:** còn 2–3 lệnh.

#### B21. Cảnh báo và Lịch sử (A4-03)
- **Vào:** B10, B14 (`home/canhbao`, `offline`), B17.
- **Ra:** popup đè mọi trang (gas đỏ + âm báo, offline vàng, người lạ kèm ảnh); trang Lịch sử 4 tab Ra vào / Nhật ký lệnh / Cảnh báo / Cảm biến, lọc ngày và người; Thành viên chỉ thấy của mình; nút "Đã xem".
- **Đạt khi:** gas, người lạ, ESP32 offline đều hiện popup và có trong danh sách.

#### B22. Blynk (A4-04)
- **Vào:** token Blynk đã mã hóa DPAPI trong `settings.json` và HTTPS API của Blynk.
- **Ra:** `BlynkService` đọc V0, V4–V7 qua HTTPS rồi chờ 1 giây sau mỗi vòng. Thay đổi giá trị được gửi qua bộ điều phối với nguồn `Remote`. App lấy số đo và trạng thái từ `IMqttService` để đồng bộ V1–V9. V9 chỉ sáng khi app kết nối broker và ESP32 online. Sự kiện `bao_dong` được giới hạn 60 giây theo từng loại. Sau khi kết nối lại, app dùng lần đọc đầu làm mốc và xử lý các thay đổi sau đó. [Hướng dẫn dashboard](blynk-dashboard.md)
- **Đạt khi:** điện thoại 4G bấm đèn → relay đổi; V0 → cửa mở (vẫn qua kiểm `ts` và khóa tạm).

#### B23. Cài đặt và Kết nối (A4-05)
- **Vào:** cấu hình ở mục 1.4 và các topic `home/cua/pin/set`, `home/cua/pin/ketqua`.
- **Ra:** trang Cài đặt cho phép đổi PIN cửa. App gửi PIN hiện tại và PIN mới qua MQTT, rồi hiện kết quả từ ESP32. Màn Kết nối hiển thị broker và trạng thái MQTT, Blynk, ESP32, đồng thời cho phép kiểm tra và lưu token Blynk. Thẻ "Wi-Fi ESP32 qua USB" cho chọn cổng COM, quét Wi-Fi, gửi Wi-Fi và IP broker cho ESP32 (A4-05, đã build và test, chưa thử trên mạch).
- **Đạt khi:** đổi ngưỡng có hiệu lực ngay không cần khởi động lại; đổi PIN chung → keypad dùng PIN mới.

#### B24–B26. Chỉ làm nếu kịp
Chống giả mạo chớp mắt (A4-06), firmware S6d (A4-07), hàn PCB (A4-08). Thứ tự cắt: S6d → chống giả mạo → USB.

### A5 — Thực nghiệm và bàn giao

#### B27. 10 kịch bản và số đo (A5-01)
- **Vào:** tab Testcase, `nhat_ky_lenh.ThoiGianMs`, CSV ở B12.
- **Ra:** bảng Thông số kỹ thuật đủ chỉ tiêu CLAUDE.md §9.

#### B28. FAR/FRR (A5-02)
- **Vào:** CSV điểm B12.
- **Ra:** biểu đồ FAR/FRR theo ngưỡng 0,20–0,70 bước 0,05, chọn ngưỡng EER, ghi vào báo cáo.

#### B29. Đóng băng bản demo, báo cáo, slide, video
- **Ra:** tag git bản demo, hướng dẫn vận hành, video dự phòng.

---

## 3. Điểm lệch giữa tài liệu, cần bạn chốt khi tới bước đó

| # | Lệch | Đề xuất |
|---|---|---|
| 1 | Đặc tả 4.2 có khung **vàng** "Không có quyền"; quyết định 14/12 chỉ còn xanh/đỏ | Khung vẫn xanh (đã nhận ra), dòng chữ dưới báo "Không có quyền mở cửa" theo K15/K17 — chốt ở B17 |
| 2 | Đặc tả 4.8 ghi ESP32 bỏ lệnh cũ hơn **5 s**; firmware `HAN_LENH_TU_XA` = **10 s** | Theo firmware (10 s), sửa đặc tả |
| 3 | Đặc tả §2, 4.4 ghi "mở cửa từ app nhập PIN"; chốt 13/12 là **mật khẩu tài khoản** | Theo chốt 13/12, sửa đặc tả |
| 4 | Topic mở cửa giữa các bản tài liệu | Đã đồng bộ theo sketch dùng `home/cua/set`, `home/cua/state` và `home/cua/ketqua` |
| 5 | Người lạ: đặc tả "quá 5 s", CLAUDE.md §8 "quá N lần" | Dùng thời gian 5 s (`NguoiLaGiay`) |

## 4. Thứ tự và phụ thuộc

```
B1 → B2 → B3 → B4 ─┬→ B7 → B8 → B9 → B10 → B11 → B12
B5 ────────────────┘                 │
                                     └→ B17 ← B15 ← B14  (B13 bạn thử song song)
B4 → B6 (khung giả, làm lúc nào cũng được)
B15 → B16, B19, B20, B22 ; B10 + B14 → B21 ; B23 sau B14
```
B5 không phụ thuộc DB, có thể làm ngay sau B1 nếu muốn thấy độ giống sớm.
