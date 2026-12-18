# Giọng nói: vấn đề hiện tại và phương án (16/12/2026)

> Ghi chú lịch sử ngày 16/12/2026. Xem [hướng dẫn Zipformer hiện tại](../huong-dan-giong-noi.md).

Ghi chú bàn giao cho người/AI làm tiếp phần giọng nói của app C#. Đọc cùng [CLAUDE.md gốc](../../CLAUDE.md) và [app/CLAUDE.md](../../app/CLAUDE.md). Chưa có gì trong file này được commit.

## 1. Trạng thái hiện tại

- Model Whisper đổi từ `ggml-base.bin` sang **`ggml-small-q5_1.bin`** (190.085.487 byte, nguồn Hugging Face `ggerganov/whisper.cpp`). File ở `app/models/whisper/` (gitignore), build tự chép sang `bin/.../models/whisper/`.
- Đã sửa `app/SmartHome/Helpers/DuongDanModelGiongNoi.cs` trỏ tới `ggml-small-q5_1.bin`. Build 0 lỗi 0 cảnh báo.
- Đã chạy được trên app thật: log 17:37:39 nạp model, 17:49:31 nói lệnh và bật quạt (L-0001, nguồn `Voice`, chế độ mock).
- `docs/huong-dan-whisper.md` vẫn ghi `ggml-base.bin`, chưa cập nhật.
- Còn sót file `app/tts/read_vi_text.exe` (xem mục 4). Lệnh xóa bị chặn, người dùng tự xóa thư mục `app/tts`.

Các lỗi đã sửa trước đó trong ngày (chưa commit): nút mic bind sai tên lệnh (`BamMicAsyncCommand` → `BamMicCommand` trong `GiongNoiPage.xaml`); chế độ mock ghi trạng thái giả lập để công tắc đổi theo (`IMqttService.GhiTrangThaiGiaLap`); chữ cảnh báo đổi theo chế độ mock; nút Mở cửa cần ESP32 online thật.

## 2. Luồng xử lý giọng nói

1. Bấm mic → `Services/Voice/GhiAmService.cs` ghi 16 kHz mono, dừng khi bấm lại hoặc đủ 8 s (`GiayToiDa`).
2. `Services/Voice/NhanDangGiongNoiService.cs` chạy Whisper.net (`WithLanguage("vi")`), **chỉ CPU** (gói `Whisper.net.Runtime` 1.8.1). Model nạp lười ở lần bấm đầu.
3. `Services/Voice/HieuLenh.cs` bỏ dấu, chữ thường, khớp từ khóa viết cứng (`bat/mo/bac`, `tat`, `phong khach`, `quat`, `nhiet do`...). Có "cua" + "mo/bat" → từ chối mở cửa.
4. `ViewModels/GiongNoiViewModel.cs` gửi lệnh qua bộ điều phối (`NguonLenh.Voice`), hiện tin nhắn chữ "Đã bật"/"Đã tắt" kèm chip tên thiết bị.

## 3. Vấn đề người dùng nêu

1. **Chậm** sau khi đổi sang model small. Chưa có số đo: log không ghi thời gian từng bước.
2. **Hiểu lệnh viết cứng** (`HieuLenh`). Bước này nhanh, không gây chậm, nhưng chỉ hiểu câu có đúng từ khóa.
3. **Muốn app nói lại** kết quả, ví dụ "Quạt đã bật", kể cả câu lỗi (người dùng đã chọn: đọc cả lỗi).

Nguyên nhân chậm (phân tích, chưa đo): chờ đến khi bấm dừng hoặc hết 8 s; Whisper small trên CPU vài giây mỗi câu, Whisper luôn xử lý theo khung 30 s; lần bấm đầu phải nạp model.

Phần cứng laptop: i7-10750H (6 nhân), RAM 16 GB, GPU NVIDIA GTX 1650 Max-Q + Intel UHD.

Lỗi phụ phát hiện thêm:
- `NapModelNeuChua` đặt `_daThuNap = true` trước khi kiểm tra file: lần đầu thiếu model thì không thử lại đến khi mở lại app.
- Thiếu model thì màn hình chỉ báo "Không nghe rõ", không báo thiếu model (tài liệu hướng dẫn ghi khác).
- Log `Khong thay model Whisper...`, `Da nap model...` không dấu, sai luật log (app/CLAUDE.md §8).

## 4. Đọc giọng (TTS): đã tìm hiểu

- Windows máy này chỉ có giọng tiếng Anh (Microsoft David, Zira); không có giọng Việt.
- Đã xem cách dự án tham khảo `D:\Dev\ansvis-time-track-app` (`ANSVISFaceMonitor/Repository/TTSRepository.cs`): gọi file ngoài `TTS\read_vi_text.exe --text "..."`. Chạy thử thì đây là Python đóng gói dùng thư viện `edge_tts` (dịch vụ đọc online không chính thức của Microsoft Edge) và **đang lỗi 403** do bản cũ. Không dùng được, cần Internet.
- Máy có Python 3.13, chưa cài `edge-tts`.
- Lưu ý bản quyền: CLAUDE.md gốc §4. Người dùng đồng ý chép file kia, nhưng file không chạy nên không dùng.

Phương án TTS (chờ người dùng chọn):
- A. `edge-tts` bản mới qua pip, giọng `vi-VN-HoaiMyNeural`. Miễn phí, không key, không chính thức, cần mạng.
- B. Azure Speech chính thức, cùng giọng. Ổn định, cần tài khoản và key (key không ghi log, không lên git).
- Với cả hai: tạo sẵn file `.wav` cho các câu cố định, app phát bằng NAudio → demo chạy offline. Câu có số đo (nhiệt độ...) tạo lúc chạy nếu có mạng, không thì chỉ hiện chữ.

## 5. Phương án tăng tốc và hiểu lệnh

| # | Việc | Hiệu quả | Ghi chú |
|---|---|---|---|
| 1 | Ghi thời gian từng bước (ghi âm, Whisper, gửi lệnh) vào log | Biết chậm ở đâu, có số cho báo cáo | Làm trước |
| 2 | Whisper trên GPU: thêm `Whisper.net.Runtime.Vulkan` hoặc `.Cuda` | Tăng tốc lớn nhất | Vulkan không cần cài CUDA; máy demo phải có card NVIDIA |
| 3 | Tham số Whisper: số luồng = 6, prompt từ vựng lệnh, bỏ timestamp | Nhanh hơn chút, nghe đúng từ lệnh hơn | Gần như không rủi ro |
| 4 | Tự dừng ghi khi im lặng ~1 s | Bớt chờ | Phải chỉnh ngưỡng thực tế |
| 5 | Nạp sẵn model khi mở app | Lần bấm đầu không khựng | Tốn RAM ngay khi mở |
| 6 | Quay về model base | Nhanh 2–3 lần | Nghe tiếng Việt kém hơn |
| 7 | Từ khóa và từ đồng nghĩa ra file cấu hình, chấp nhận sai 1–2 chữ | Hiểu đúng hơn | Không giúp nhanh; vẫn là luật, đúng phạm vi (không dùng mô hình ngôn ngữ) |

Thứ tự đề xuất: 1 → 3 → 2 → 5, sau đó sửa lỗi nạp model một lần và đổi chữ phản hồi thành "Quạt đã bật", cuối cùng TTS. Phần 4 và 7 làm nếu còn thời gian.

## 6. Chờ người dùng quyết định

- Duyệt làm mục 1 và 3 (rồi 2) ở bảng trên chưa.
- TTS dùng phương án A hay B.
- Có cập nhật `docs/huong-dan-whisper.md` sang model small không.

## 7. Luật cần nhớ khi làm tiếp

- Trình phương án, chờ duyệt rồi mới sửa. Không commit nếu người dùng chưa yêu cầu; commit không thêm dòng Co-Authored-By.
- Lệnh thiết bị đi qua `Services/DieuPhoi`. Service mới có interface trong `Services/Interfaces/`, đăng ký ở `App.xaml.cs` `DangKyDichVu`.
- Log tiếng Việt có dấu, mẫu có tham số. Không log PIN, mật khẩu, token, key.
- Kiểm chứng: `dotnet build` 0 cảnh báo mới, `dotnet test` đạt (lần gần nhất 192/192), thử thật trên màn Giọng nói.
