# Hướng dẫn tải model Whisper (nhận diện giọng nói)

Tính năng Giọng nói (A4-02) dùng [Whisper.net](https://github.com/sandrohanea/whisper.net) chạy offline trên máy, không gọi dịch vụ nào qua Internet. Model không đưa lên git (đã có trong `app/.gitignore`), mỗi máy chạy app phải tự tải về một lần.

## 1. Tải file model

- Nguồn model: kho [ggerganov/whisper.cpp](https://huggingface.co/ggerganov/whisper.cpp/tree/main) trên Hugging Face (định dạng GGML, Whisper.net dùng trực tiếp được).
- File cần tải: **`ggml-base.bin`** (khoảng 142 MB, đa ngôn ngữ, đủ dùng cho vài câu lệnh tiếng Việt ngắn).
  - Nếu máy yếu, có thể thử `ggml-tiny.bin` (~75 MB) nhưng độ chính xác thấp hơn.
  - Nếu cần độ chính xác cao hơn, có thể thử `ggml-small.bin` (~466 MB), đổi lại chuyển chậm hơn.
- Link tải trực tiếp (có thể dán thẳng vào trình duyệt hoặc dùng để tải bằng công cụ dòng lệnh):
  `https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin`

## 2. Đặt file vào đúng chỗ

Đặt file đã tải vào:

```
app/models/whisper/ggml-base.bin
```

Thư mục `app/models/whisper/` chưa có sẵn — tự tạo nếu chưa có. Khi build, file này sẽ được chép cạnh file `.exe` (xem `SmartHome.csproj`, mục `None Include="..\models\whisper\*.bin"`).

**Không commit file này lên git** — `app/.gitignore` đã chặn cả thư mục `models/`.

## 3. Đổi tên file khác `ggml-base.bin`

Nếu dùng model khác (`ggml-tiny.bin`, `ggml-small.bin`...), đổi tên file thành `ggml-base.bin` sau khi tải, hoặc sửa lại đường dẫn trong [`Helpers/DuongDanModelGiongNoi.cs`](../app/SmartHome/Helpers/DuongDanModelGiongNoi.cs) cho khớp.

## 4. Kiểm tra

Mở app, vào màn **Giọng nói**. Nếu thiếu file model, màn hình báo lỗi rõ ràng (không mở được mic) thay vì app bị treo hoặc sập. Sau khi đặt đúng file, bấm micro và thử nói một câu lệnh ngắn (ví dụ "bật đèn phòng khách") để kiểm tra.
