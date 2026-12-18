# Luật code app SmartHome (WPF + MVVM)

Đọc cùng [CLAUDE.md gốc](../CLAUDE.md). Luật máy kiểm tra được nằm trong `.editorconfig` (cảnh báo khi build) và `SmartHome.Tests/KienTruc` (test quy ước). File này ghi phần còn lại. Thêm luật khi thật sự lặp lại, giữ ngắn.

**Nguyên tắc chung: đây là đồ án, code base đủ dùng, không làm phức tạp.** Không thêm lớp trừu tượng, Repository, base class, pattern khi chưa có ít nhất 2 chỗ cần. Ưu tiên cách ngắn, dễ đọc, kịp tiến độ.

**Chuẩn:** .NET 9, WPF, MVVM (CommunityToolkit.Mvvm), DI bằng Microsoft.Extensions.Hosting, EF Core SQLite, MQTTnet, Serilog, xUnit.

## 1. Kiến trúc MVVM
- `Views/`: chỉ XAML + binding. Code-behind chỉ có `InitializeComponent()`. Trang con ở `Views/Pages/`, thành phần dùng lại ở `Views/Controls/`.
- `ViewModels/`: kế thừa `ViewModelBase`, dùng `[ObservableProperty]`, `[RelayCommand]`. Không gọi `MessageBox`/`Window` trực tiếp; dùng `IDialogService`.
- `Services/`: làm việc với bên ngoài (MQTT, DB, camera, Blynk). `Models/`: dữ liệu thuần.
- `Models/`, `Services/Interfaces/`, `Services/DieuPhoi/` không dùng WPF, MQTTnet, EF Core (test kiến trúc chặn).
- **Mọi lệnh điều khiển thiết bị đi qua bộ điều phối** (`Services/DieuPhoi`), ghi `nhat_ky_lenh`. Không gửi MQTT thẳng từ ViewModel.

## 2. Luồng và hiệu năng
- Giữ UI phản hồi trong lúc chạy MQTT, DB, camera và nhận dạng giọng nói. Dùng `async` hoặc tác vụ nền.
- Nhận dạng giọng nói offline bằng Zipformer-vi int8 2025-04-20 qua Sherpa-ONNX. `ZipformerService` chạy trên CPU và nạp model ở nền. [Hướng dẫn giọng nói](../docs/huong-dan-giong-noi.md)
- Cập nhật UI từ luồng nền qua `Dispatcher` (hoặc để ViewModel nhận sự kiện rồi `Dispatcher.InvokeAsync`).
- Cấm `.Result`, `.Wait()`. Cấm `async void` trừ hàm xử lý sự kiện.
- Camera xử lý 5–10 khung/giây, không xử lý mọi khung.
- Mỗi thao tác DB mở `DbContext` ngắn qua `IDbContextFactory`.

## 3. Giải phóng tài nguyên
- `DbContext`, `Mat` (OpenCV), stream: dùng `using`.
- Service giữ tài nguyên lâu (MQTT, camera) cài `IAsyncDisposable`, đăng ký Singleton để DI tự đóng khi tắt app.
- Đăng ký sự kiện `+=` thì hủy `-=` khi đóng màn hình.

## 4. Tái sử dụng
- Thành phần dùng ở từ 2 màn hình trở lên → UserControl trong `Views/Controls/`, nhận dữ liệu qua `DependencyProperty`.
- Màu, font, style chỉ đặt trong `Resources/`. Không gõ cứng mã màu trong View.
- Đổi giao diện theo trạng thái: dùng `DataTrigger` trong Style. `Converter` (`Converters/`) chỉ khi cần chuyển giá trị.
- Kế thừa: chỉ `ViewModelBase`. Không tạo cây kế thừa sâu.

## 5. Đặt tên
- PascalCase cho lớp, hàm, thuộc tính; `_camelCase` cho trường private; interface bắt đầu bằng `I`.
- Tên nghiệp vụ tiếng Việt không dấu, khớp firmware/DB (`DenPhongKhach`, `NhatKyLenh`). Hậu tố tiếng Anh theo vai trò: `...ViewModel`, `...Page`, `...Service`, `I...Service`.
- Tên đăng nhập người dùng chỉ gồm `a-z`, `0-9`, `_`. Trường `by` trong payload MQTT dùng tên đăng nhập này (ESP32 và LCD không xử lý được chữ có dấu).
- `Helpers/` đặt tên file theo đúng việc nó làm (`SuKienLog.cs`, `MaLenh.cs`), không tạo file gom chung kiểu `Utils.cs`.

## 6. Interface và DI
- Mỗi Service có interface trong `Services/Interfaces/`. ViewModel chỉ biết interface.
- Đăng ký trong `App.xaml.cs` → `DangKyDichVu`. Service dùng chung: Singleton. ViewModel trang: Transient.

## 7. Bắt lỗi
- Bắt ở "biên": nút bấm dùng `ChayAsync` của `ViewModelBase`; vòng lặp nền (MQTT, camera) try/catch **trong** vòng lặp để lỗi một lần không làm chết vòng lặp; lỗi lọt ra ngoài do 3 bộ bắt toàn cục trong `App.xaml.cs` xử lý.
- Không `catch {}` rỗng. Bắt lỗi cụ thể khi có thể. Ném lại bằng `throw;`.
- Việc bình thường (đăng nhập sai, lệnh bị chặn) trả kết quả, không ném exception.
- Người dùng thấy thông báo tiếng Việt dễ hiểu; stack trace chỉ ở log.

## 8. Ghi log
- Dùng `ILogger<T>` (tiêm qua constructor). Mức tối thiểu chỉnh trong `appsettings.json`.
- Mỗi ngày 2 file trong `data/logs/`: `app-yyyy-MM-dd.log` ghi mọi dòng; `loi-yyyy-MM-dd.log` chỉ chép lại Warning trở lên để soi lỗi nhanh. Ngày không có cảnh báo/lỗi thì không có file `loi-`. Không tự xóa file cũ, người dùng tự dọn.
- Mỗi lần chạy có khung đầu (số lần chạy trong ngày, giờ, phiên bản, thư mục data, broker) và khung cuối (thời gian chạy, số lỗi, số cảnh báo). Thiếu khung cuối = lần chạy đó bị sập hoặc tắt ngang.
- File theo ngày lúc **mở** app: chạy qua nửa đêm thì vẫn ghi tiếp vào file ngày cũ.
- Mẫu log là chuỗi cố định có tham số: `_logger.LogWarning("Mất broker, thử lại sau {Giay} s", giay)`. Không nối chuỗi.
- Câu log viết tiếng Việt có dấu, theo thứ tự: làm gì → kết quả → vì sao → (nếu có) làm gì tiếp. Mã sự kiện, topic, mã kết quả MQTT (`CUA_MO`, `KHOA_TAM`) giữ không dấu.
- Mỗi lệnh thiết bị có mã `L-0001` tăng dần (`Helpers/MaLenh.cs`, đếm lại mỗi lần chạy). Bộ điều phối đẩy vào `LogContext` tên `MaLenhHienThi`, giá trị dạng `" {L-0042}"`, để mọi dòng của lệnh đó in kèm mã.
- Một lỗi chỉ log một lần, ở chỗ bắt cuối cùng; lớp bên trong chỉ `throw;`.
- Lỗi lặp lại (mất broker, thử lại mỗi 5 s): lần đầu `Warning`, các lần sau `Debug`, khi khôi phục `Information` kèm thời gian mất kết nối và số lần thử.
- Mức: `Debug` chi tiết dò lỗi · `Information` sự kiện bình thường quan trọng · `Warning` bất thường nhưng chạy tiếp · `Error` thao tác thất bại · `Critical` app sắp sập.
- Sự kiện quan trọng kèm mã cố định trong `Helpers/SuKienLog.cs`: `_logger.LogInformation(SuKienLog.CuaMo, "Mo cua boi {NguoiDung}", ten)`. Dòng log in `[CUA_MO]` để lọc. Thêm mã mới khi cần, không đổi số đã có.
- `CheBiMatEnricher` tự thay giá trị PIN/mật khẩu/token trong thuộc tính log bằng `***` (theo tên `{Pin}`, `{MatKhau}`… và theo khóa `"old"`, `"new"`, `password=`… trong chuỗi). Đây là lớp chặn cuối, không thay cho luật ở §9. Câu chữ cố định trong mẫu log và nội dung exception không được che.
- Chỉ ghi file `.log` dạng chữ. Số đo thời gian cho báo cáo ghi cột `thoi_gian_ms` trong DB, không ghi file riêng.
- Log file cho dò lỗi kỹ thuật. Lịch sử người dùng xem (`nhat_ky_lenh`, `log_ra_vao`, `canh_bao`) ghi vào DB, không trộn.

## 9. Bảo mật
- Không ghi PIN, mật khẩu, token, embedding vào log.
- Mật khẩu tài khoản được băm PBKDF2 (`Rfc2898DeriveBytes.Pbkdf2`). Token Blynk được mã hóa DPAPI khi lưu vào `settings.json`. PIN cửa lưu trong `Preferences` trên ESP32.
- Không copy code, server, API key, SDK của công ty (CLAUDE.md gốc §4).

## 10. Kích thước file và hàm
Con số để tự kiểm khi viết, không có công cụ đo tự động. Vượt thì tách khi đang sửa file đó, không cần dừng lại refactor riêng.
- File: tối đa khoảng **300 dòng**. Quá thì tách theo trách nhiệm (ví dụ `MqttService` tách phần đọc payload ra `MqttPayload.cs`).
- Hàm: tối đa khoảng **40 dòng**, lồng `if`/vòng lặp không quá 3 tầng. Quá thì tách hàm con có tên nói rõ việc.
- Tham số hàm: tối đa khoảng **4**. Nhiều hơn thì gom vào một record.
- ViewModel chỉ giữ trạng thái màn hình và gọi Service; logic dài chuyển sang Service.

## 11. Kiểm chứng
- Mỗi phần: `dotnet build` không lỗi, không thêm cảnh báo mới; `dotnet test` đạt.
- Logic điều phối, quyền, phân tích lệnh giọng nói phải có test.
- Không viết test cho helper nhỏ hay giao diện. Chỉ viết khi có logic quyết định (điều phối, quyền, bảo mật, phân tích lệnh).
