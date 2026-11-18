# Đồ án tốt nghiệp – Nhà thông minh nhận diện khuôn mặt, điều khiển giọng nói, tích hợp AI

Sinh viên: Nguyễn Đan Trường – MSSV 22810440315 – Ngành CNKT Điều khiển & Tự động hóa, ĐH Điện lực.
Cập nhật: 17/11/2026. File này tổng hợp mọi quyết định đã chốt, để Claude / Claude Code / Codex đọc trước khi làm việc.

## 1. Đề tài và 5 nhiệm vụ được giao
Tên: Nhà thông minh xử lý nhận diện bằng khuôn mặt, điều khiển thiết bị bằng giọng nói, tích hợp AI, có website HOẶC app desktop điều khiển thiết bị.
1. Kiến trúc: nhận diện khuôn mặt, giọng nói, cảm biến môi trường/an ninh, tải điện.
2. Mô-đun AI nhận diện + xử lý lệnh giọng nói + phối hợp với bộ điều khiển; giao diện hiển thị trạng thái, điều khiển.
3. Mô hình thực nghiệm; đánh giá độ chính xác nhận diện, thời gian đáp ứng, xử lý người dùng không hợp lệ, mất kết nối.
4. Giám sát/điều khiển từ xa qua Internet, lưu dữ liệu, cảnh báo, phân quyền; cơ chế an toàn để lệnh từ xa không gây nguy hiểm.
5. Thực nghiệm theo kịch bản; bàn giao sơ đồ, mã nguồn, tham số, hướng dẫn vận hành, báo cáo.

## 2. Thời hạn
Còn khoảng 1 tháng: 17/11/2026 → 17/12/2026. Ngày nộp báo cáo / ngày bảo vệ chính xác: CHƯA biết.

## 3. Quyết định đã chốt
| Hạng mục | Chốt |
|---|---|
| Giao diện | App desktop C# (WinForms/WPF). Thầy cho chọn web hoặc app desktop. Không làm website. |
| Máy AI trung tâm | Laptop (không dùng Raspberry Pi) |
| Giao tiếp | MQTT thay Blynk. Thư viện C#: MQTTnet. Broker: HiveMQ Cloud (TLS) cho điều khiển từ xa + Mosquitto cục bộ để test |
| Điều khiển từ xa | App chạy trên máy khác ngoài mạng nhà, kết nối broker cloud |
| Khóa cửa | Giữ servo SG90 hiện có; vân tay AS608 + PIN làm phương án dự phòng khi mất mạng |
| Nhận diện khuôn mặt | Model có sẵn, KHÔNG train. Chỉ đăng ký 5–10 ảnh/người, so khớp embedding theo ngưỡng. Thư viện mở (OpenCvSharp / ONNX Runtime + YuNet/SFace hoặc ArcFace) – CHƯA chốt cụ thể |
| Giọng nói | Whisper.net (tiếng Việt, offline), bấm nút để nói, hiểu lệnh bằng luật từ khóa |
| CSDL | SQLite |
| Camera | Webcam USB cắm laptop |
| Mạch | Giữ breadboard đến S3; đầu S4 chuyển sang PCB đục lỗ (header cái, terminal vít, tụ lọc cho servo) |
| Quản lý tiến độ | Scrum rút gọn, sprint 1 tuần, file Excel Ke_hoach_Sprint_Do_an_Nha_thong_minh.xlsx |

Đã bỏ khỏi phạm vi: website, ESP32 thứ 2, mô hình ngôn ngữ, Telegram/email, PCB đặt in, đổi DHT22.
Chỉ làm nếu kịp: chống giả mạo bằng ảnh (chớp mắt), loa phản hồi TTS.

## 4. Lưu ý bản quyền
Sinh viên đang làm dự án chấm công khuôn mặt bằng C# cho công ty. KHÔNG copy code, server, API key hay SDK thương mại của công ty vào đồ án. Chỉ dùng lại kiến thức; muốn dùng lại code phải xin phép lead.

## 5. Kiến trúc
```
Webcam ─┐
Micro  ─┼─▶ App C# trên laptop (bộ não: nhận diện mặt, giọng nói, bộ điều phối + lớp an toàn, SQLite, giao diện)
        │        │ MQTT (MQTTnet)
        │        ▼
        │   Broker MQTT (HiveMQ Cloud / Mosquitto) ◀──── App C# trên máy khác (điều khiển từ xa)
        │        │
        │        ▼
        └── ESP32 V2.5 (bàn tay): relay, servo cửa, cảm biến, LCD, vân tay/PIN, còi
```
Nguyên tắc: mọi nguồn lệnh (khuôn mặt, giọng nói, nút bấm, từ xa) đều đi qua CÙNG bộ điều phối kiểm tra quyền + an toàn rồi mới publish xuống ESP32. ESP32 chỉ báo "đã làm" bằng trạng thái thật (retained). An toàn tại chỗ (gas → còi + quạt hút) chạy trên ESP32, không phụ thuộc mạng.

## 6. Phần cứng đã có từ đồ án chuyên ngành (firmware SmartHome_ESP32.ino V2.5)
ESP32-WROOM-32U 38 chân. Pinout:
- Vào: DHT11 GPIO4, MQ-2 GPIO35, PIR GPIO34, TTP223 phòng khách GPIO36, phòng ngủ GPIO39, AS608 UART2 RX16/TX17, keypad hàng 13/12/14/27 cột 26/25/33/32.
- Ra: relay (active LOW) quạt hút GPIO5, đèn phòng khách GPIO18, đèn hành lang GPIO19, đèn phòng ngủ GPIO23; servo GPIO2 (0° đóng, 90° mở); còi GPIO15; 2 LCD 20x4 I2C (0x26 môi trường, 0x27 cửa) SDA21/SCL22.
- Gần hết GPIO dùng được. GPIO2 và GPIO12 là chân strapping.
- Đã có: máy trạng thái gas An toàn → Cảnh báo (≥1800) → Thông gió (≤1500, quạt thêm 30 s); cửa vân tay + PIN, sai 3 lần khóa tạm 10 s, tự đóng sau 5 s, menu Admin (Master PIN); PIR bật đèn hành lang 10 s; khởi động tắt hết relay; chạy offline khi không có Wi-Fi.
- Blynk hiện dùng: V0 mở cửa, V1 nhiệt độ, V2 độ ẩm, V3 gas, V4 đèn PK, V5 đèn HL, V6 đèn PN, V7 quạt, V8 trạng thái cửa, event "bao_dong".
- Việc cần sửa: tách Wi-Fi/Blynk token/Master PIN sang secrets.h (không commit); bỏ log in PIN ra Serial; mở cửa từ xa hiện không có xác nhận (sẽ thêm PIN + timeout lệnh); tài liệu cũ lệch code (khóa tạm 10 s vs 60 s, Email đã bỏ, quạt theo nhiệt độ chưa có).

## 7. Kế hoạch sprint
| Sprint | Thời gian | Mục tiêu demo |
|---|---|---|
| S1 | 17–23/11 | ESP32 V2.5 chạy MQTT thay Blynk, kết nối broker cloud; khung app C# kết nối MQTT |
| S2 | 24–30/11 | App C#: đứng trước camera thì cửa mở; người lạ bị từ chối, chụp ảnh, cảnh báo, ghi log |
| S3 | 01–07/12 | App C#: đăng nhập, phân quyền Admin/Thành viên/Khách, bảng điều khiển, lịch sử, cảnh báo; điều khiển từ máy ngoài mạng |
| S4 | 08–14/12 | Giọng nói (Whisper.net), lớp an toàn lệnh từ xa, PCB đục lỗ + mô hình nhà |
| S5 | 15–17/12 | 10 kịch bản thực nghiệm, báo cáo, slide, video |

## 8. Chi tiết kỹ thuật đã thống nhất cho nhận diện mở cửa
- Lấy mặt lớn nhất; bỏ mặt nhỏ hơn ~80 px.
- Mở cửa chỉ khi 3 khung hình liên tiếp cùng ra một người đủ ngưỡng + có quyền; cooldown ~10 s.
- Payload lệnh kèm thời điểm gửi, ví dụ {"cmd":"OPEN","by":"Truong","ts":...}; ESP32 bỏ lệnh đến trễ.
- Người lạ quá N lần → chụp ảnh, cảnh báo, ghi log.
- Chọn ngưỡng bằng thực nghiệm, vẽ FAR/FRR theo ngưỡng cho báo cáo.

## 9. Chỉ tiêu và kịch bản thực nghiệm
Chỉ tiêu: độ chính xác nhận diện, FAR, FRR, độ chính xác lệnh giọng nói (có/không ồn), thời gian mặt → mở cửa, giọng nói → relay, lệnh từ xa → relay, xử lý ảnh giả/người lạ, thời gian phát hiện offline và kết nối lại.
Kịch bản: (1) chủ nhà về, (2) người lạ, (3) ảnh giả, (4) giọng nói có/không ồn, (5) điều khiển từ xa qua 4G, (6) tài khoản khách cố mở cửa, (7) gas khi đã rút Internet, (8) rút Internet, (9) rút điện/Wi-Fi ESP32, (10) lệnh từ xa đến trễ.

## 10. Việc còn mở
- Ngày nộp báo cáo và ngày bảo vệ.
- Thư viện nhận diện cụ thể cho C# (đang chờ biết dự án chấm công dùng gì để tránh vướng bản quyền).
- Đặt mua webcam, micro, loa.
