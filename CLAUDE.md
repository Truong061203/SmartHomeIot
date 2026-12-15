# Đồ án tốt nghiệp – Nhà thông minh nhận diện khuôn mặt, điều khiển giọng nói, tích hợp AI
Sinh viên: Nguyễn Đan Trường – MSSV 22810440315 – Ngành CNKT Điều khiển & Tự động hóa, ĐH Điện lực.

Cập nhật: 13/12/2026. File này tổng hợp mọi quyết định đã chốt, để Claude / Claude Code / Codex đọc trước khi làm việc.

## 0. Trạng thái và việc tiếp theo

Đây là nơi duy nhất ghi trạng thái hiện tại. Các tài liệu khác trỏ về mục này.

- **Firmware:** V2.5 (có chống rung nút chạm 60 ms) đã nạp lên mạch và thử offline ngày 11/12. Đạt: vân tay, PIN đúng, sai PIN 3 lần khóa tạm 10 s, menu Admin, đèn/PIR/nút chạm, gas (An toàn → Cảnh báo → Thông gió). **Chưa thử:** Blynk, mất Wi-Fi. **Lỗi nhỏ chưa sửa:** đèn phòng khách tự sáng mỗi lần reset (chân GPIO36 đọc HIGH lúc khởi động; phương án: lúc khởi động thấy đang chạm thì bỏ qua đến khi nhả).
- **Thiết kế app:** bản thiết kế giao diện đã đủ để làm app C#.
- **Firmware V3.0-S6c (12–13/12):** đã gỡ Blynk SDK; MQTT (PubSubClient) điều khiển đèn/quạt, `state` retained, `home/moitruong` mỗi 5 s, Last Will; cửa qua `home/cua/set` (NTP, hạn lệnh 10 s, khóa tạm), đổi PIN qua `home/cua/pin/set`. **Chưa biên dịch, chưa thử trên mạch** (việc A3-01). Cách thử ở [README](README.md). Địa chỉ broker khai báo `MQTT_BROKER_IP` trong `secrets.h`; `secrets.example.h` chưa thêm dòng này.
- **App C#:** đã có khung ở `app/` (.NET 9 WPF, DI, log, bắt lỗi toàn cục, test kiến trúc; build 0 cảnh báo, test đạt). Chưa commit. Model nhận diện InsightFace `buffalo_s` (`det_500m.onnx` tìm mặt, `w600k_mbf.onnx` lấy embedding) ở `app/models/buffalo_s/`; chỉ dùng phi thương mại, ghi nguồn trong báo cáo.
- **Kế hoạch (chốt 13/12):** làm camera, thêm thành viên và nhận diện trước (A1–A2), MQTT và cửa sau (A3). Chi tiết từng việc ở Google Sheet "Ke_hoạch_Sprint_V3", tab Sprint; tóm tắt ở mục 7.
- **Việc tiếp theo:** A1 (Resources, SQLite, Đăng nhập, Shell, webcam, tìm mặt, embedding). Sinh viên tự nạp và thử firmware S6b/S6c bằng MQTT Explorer xen giữa, xong trước 16/12.
- **Mở cửa trên app (chốt 13/12):** app hỏi lại mật khẩu tài khoản của người bấm, không hỏi PIN chung. PIN chung chỉ dùng ở keypad; Admin đổi PIN chung từ màn Cài đặt qua MQTT (A4-05). Chi tiết ở [kế hoạch firmware](docs/firmware-v3-plan.md#lát-3--s6c-cửa-qua-mqtt-và-kiểm-tra-an-toàn).
- **Nhắc:** đổi PIN mở cửa mặc định vì đã lộ trong log đã dán.

## 1. Đề tài và 5 nhiệm vụ được giao

Tên: Nhà thông minh xử lý nhận diện bằng khuôn mặt, điều khiển thiết bị bằng giọng nói, tích hợp AI, có website HOẶC app desktop điều khiển thiết bị.
1. Kiến trúc: nhận diện khuôn mặt, giọng nói, cảm biến môi trường/an ninh, tải điện.
2. Mô-đun AI nhận diện + xử lý lệnh giọng nói + phối hợp với bộ điều khiển; giao diện hiển thị trạng thái, điều khiển.
3. Mô hình thực nghiệm; đánh giá độ chính xác nhận diện, thời gian đáp ứng, xử lý người dùng không hợp lệ, mất kết nối.
4. Giám sát/điều khiển từ xa qua Internet, lưu dữ liệu, cảnh báo, phân quyền; cơ chế an toàn để lệnh từ xa không gây nguy hiểm.
5. Thực nghiệm theo kịch bản; bàn giao sơ đồ, mã nguồn, tham số, hướng dẫn vận hành, báo cáo.

## 2. Thời hạn

Mốc triển khai nội bộ xem ở mục 7. Ngày nộp báo cáo và ngày bảo vệ chính thức chưa được xác nhận.

## 3. Quyết định đã chốt

| Hạng mục | Chốt |
| --- | --- |
| Giao diện |  App desktop C# (WinForms/WPF) trên laptop tại nhà. Điều khiển từ xa bằng dashboard Blynk. |
| Máy AI trung tâm |  Laptop (không dùng Raspberry Pi) |
| Giao tiếp |  MQTT thay Blynk trong firmware. Thư viện C#: MQTTnet. Broker: Mosquitto cục bộ trên laptop. App C# nhận lệnh từ Blynk và phản chiếu trạng thái lên dashboard qua HTTPS |
| Điều khiển từ xa |  Điện thoại/web → Blynk cloud → app C# (laptop nhà) → MQTT → ESP32. Chốt 08/12/2026: không dùng HiveMQ bridge trong giai đoạn này |
| Khóa cửa |  Giữ servo SG90 hiện có; vân tay AS608 + PIN làm phương án dự phòng khi mất mạng |
| Nhận diện khuôn mặt |  Model có sẵn, KHÔNG train. Chỉ đăng ký 1–3 ảnh/người (tối thiểu 1), so khớp embedding theo ngưỡng. Thư viện mở (OpenCvSharp / ONNX Runtime + https://github.com/deepinsight/insightface) |
| Giọng nói |  Whisper.net (tiếng Việt, offline), bấm nút để nói, hiểu lệnh bằng luật từ khóa |
| CSDL |  SQLite trên laptop |
| Camera |  Webcam USB cắm laptop |
| Mạch |  Giữ breadboard đến S3; đầu S4 chuyển sang PCB đục lỗ (header cái, terminal vít, tụ lọc cho servo) |
| Quản lý tiến độ |  Theo sprint S0 và A1–A5 ở mục 7 và Google Sheet "Ke_hoạch_Sprint_V3" |
| Dữ liệu khuôn mặt |  Ảnh đăng ký lưu ở `data/faces/<tên đăng nhập>/01.jpg…03.jpg`, CSDL ở `data/smarthome.db`. Embedding lưu trong SQLite. Không lưu ảnh người lạ (chốt 14/12). Thư mục gốc `data/` đổi được trong Cài đặt. Tên đăng nhập không đổi được sau khi tạo (màn Sửa thành viên khóa ô này) |

Đã bỏ khỏi phạm vi: website, ESP32 thứ 2, mô hình ngôn ngữ, Telegram/email, PCB đặt in

Chỉ làm nếu kịp: chống giả mạo bằng ảnh (chớp mắt), loa phản hồi TTS.

## 4. Lưu ý bản quyền

Sinh viên đang làm dự án chấm công khuôn mặt bằng C# cho công ty. KHÔNG copy code, server, API key hay SDK thương mại của công ty vào đồ án. Chỉ dùng lại kiến thức; và có thể dùng 1 số phần trong đấy đẻ triển khai được dự án .

## 5. Kiến trúc (chốt 08/12/2026)

```
Webcam và micro ──► App C# tại nhà ◄──► Mosquitto ◄──► ESP32
                             │
                           HTTPS
                             │
                       Blynk Cloud ◄──► Điện thoại/web
```
App C# nhận lệnh từ Blynk qua HTTPS và chuyển qua bộ điều phối để áp dụng quyền và quy tắc an toàn theo nguồn lệnh. App phản chiếu trạng thái ESP32 từ Mosquitto lên dashboard. Gas → còi và quạt hút vẫn xử lý tại chỗ trên ESP32.

## 6. Phần cứng đã có từ đồ án chuyên ngành (firmware SmartHome_ESP32.ino V2.5)

ESP32-WROOM-32U 38 chân. Pinout:
- Vào: DHT11 GPIO4, MQ-2 GPIO35, PIR GPIO34, TTP223 phòng khách GPIO36, phòng ngủ GPIO39, AS608 UART2 RX16/TX17, keypad hàng 13/12/14/27 cột 26/25/33/32.
- Ra: relay (active LOW) quạt hút GPIO5, đèn phòng khách GPIO18, đèn hành lang GPIO19, đèn phòng ngủ GPIO23; servo GPIO2 (0° đóng, 90° mở); còi GPIO15; 2 LCD 20x4 I2C (0x26 môi trường, 0x27 cửa) SDA21/SCL22.
- Gần hết GPIO dùng được. GPIO2 và GPIO12 là chân strapping.
- Đã có: máy trạng thái gas An toàn → Cảnh báo (≥1800) → Thông gió (≤1500, quạt thêm 30 s); cửa vân tay + PIN, sai 3 lần khóa tạm 10 s, tự đóng sau 5 s, menu Admin (Master PIN); PIR bật đèn hành lang 10 s; khởi động tắt hết relay; chạy offline khi không có Wi-Fi.
- (Bản V2.5, đã gỡ khỏi firmware từ S6b) Blynk dùng: V0 mở cửa, V1 nhiệt độ, V2 độ ẩm, V3 gas, V4 đèn PK, V5 đèn HL, V6 đèn PN, V7 quạt, V8 trạng thái cửa, event "bao_dong".
- V2.5 đọc cấu hình Wi-Fi/Blynk từ `secrets.h`. S6a đã đổi log khi nạp PIN, giữ log từng phím để test keypad và giữ Master PIN ở vị trí hiện tại. Còn thử trên ESP32. Nút mở cửa trên app C# V3.0 hỏi lại mật khẩu tài khoản (chốt 13/12). V0 trên Blynk được miễn PIN theo kế hoạch. Cả hai vẫn chịu kiểm tra hạn lệnh và khóa tạm.

## 7. Kế hoạch sprint

Chốt 13/12/2026. Chi tiết từng việc (đầu vào, đầu ra, nghiệm thu, ước lượng, tình trạng) ở Google Sheet "Ke_hoạch_Sprint_V3", tab Sprint. Bảng dưới chỉ là tóm tắt; khi lệch thì Sheet đúng.

| Sprint | Thời gian | Mục tiêu demo |
|---|---|---|
| S0 | 08–12/12 | Nền tảng: thiết kế, bảng topic, thử V2.5 offline, khung app. Firmware S6b/S6c đã viết, chưa thử trên mạch. |
| A1 | 13–14/12 | Khung app (Resources, SQLite, Đăng nhập cửa sổ riêng, Shell theo vai trò); webcam, tìm mặt bằng `det_500m.onnx`, embedding bằng `w600k_mbf.onnx` |
| A2 | 15/12 | Màn Thành viên, đăng ký 1–3 ảnh/người, nhận diện 3 khung liên tiếp, người lạ bị từ chối và cảnh báo, màn Camera, ngưỡng sơ bộ |
| A3 | 16/12 | Thử firmware S6b/S6c trên mạch, MqttService, bộ điều phối, màn Cửa, mặt đến mở cửa |
| A4 | 17/12 | Màn Thiết bị, giọng nói, cảnh báo và lịch sử, Blynk, Cài đặt (Wi-Fi qua USB, PIN chung). Chỉ làm nếu kịp: chống giả mạo, S6d, hàn PCB |
| A5 | 18/12 | 10 kịch bản, FAR/FRR, đóng băng bản demo, báo cáo, slide, video |

Các lát firmware vẫn giữ tên S6a–S6d theo kế hoạch firmware. Nếu sát ngày, cắt theo thứ tự: S6d, chống giả mạo, phần USB của Cài đặt (làm mockup).

Xem [kế hoạch triển khai](docs/firmware-v3-plan.md#5-thứ-tự-triển-khai) và [cấu hình mạng V3.0](docs/firmware-v3-plan.md#9-cấu-hình-mạng-v30-và-demo) để biết đầu vào và cách kiểm tra từng phần.

## 8. Chi tiết kỹ thuật đã thống nhất cho nhận diện mở cửa

- Lấy mặt lớn nhất; bỏ mặt nhỏ hơn \~80 px.
- Mở cửa chỉ khi 3 khung hình liên tiếp cùng ra một người đủ ngưỡng + có quyền; cooldown \~10 s.
- Payload lệnh kèm thời điểm gửi, ví dụ {"cmd":"OPEN","by":"Truong","ts":...}; ESP32 bỏ lệnh đến trễ.
- Người lạ quá N lần → cảnh báo, ghi log (không lưu ảnh).
- Chọn ngưỡng bằng thực nghiệm, vẽ FAR/FRR theo ngưỡng cho báo cáo.

## 9. Chỉ tiêu và kịch bản thực nghiệm

Chỉ tiêu: độ chính xác nhận diện, FAR, FRR, độ chính xác lệnh giọng nói (có/không ồn), thời gian mặt → mở cửa, giọng nói → relay, lệnh từ xa → relay, xử lý ảnh giả/người lạ, thời gian phát hiện offline và kết nối lại.

Kịch bản: (1) chủ nhà về, (2) người lạ, (3) ảnh giả, (4) giọng nói có/không ồn, (5) điều khiển từ xa qua 4G, (6) tài khoản khách cố mở cửa, (7) gas khi đã rút Internet, (8) rút Internet, (9) rút điện/Wi-Fi ESP32, (10) lệnh từ xa đến trễ

## 10. Quy trình làm việc với AI

1. **Xác định một việc.** Đọc hiện trạng và nêu mục tiêu, file hoặc mục được sửa, rủi ro, thứ tự thực hiện và tiêu chí nghiệm thu. Ghi các phát hiện ngoài phạm vi để xử lý riêng.
2. **Duyệt trước khi sửa.** Trình phương án và chờ người dùng duyệt trước khi sửa code, tài liệu, cấu hình hoặc chạy triển khai. Trong lúc chờ, chỉ đọc, phân tích và làm rõ. Khi có phương án khác nhau ảnh hưởng đến kiến trúc, hành vi hoặc phạm vi, nêu ưu nhược điểm để người dùng chọn.
3. **Đọc đúng ngữ cảnh.** Dùng README để nạp và kiểm tra V2.5, đặc tả để đối chiếu yêu cầu, kế hoạch V3.0 để xem thứ tự triển khai. Chỉ lấy đoạn code, tài liệu và log cần cho việc đang làm. Che thông tin bí mật và dữ liệu nhận diện cá nhân khi dùng ví dụ hoặc chia sẻ log.
4. **Sửa từng phần và kiểm chứng.** Mỗi phần có một phạm vi, một cách kiểm tra và kết quả trước khi chuyển sang phần kế tiếp. Ghi rõ kết quả đọc code, kết quả chạy thử và phần còn chờ thiết bị. Với cửa, gas và mất kết nối, cần thử trên ESP32 trước khi đánh dấu đã kiểm chứng trên mạch.
5. **Bàn giao gọn.** Khi đổi việc hoặc mở chat mới, ghi quyết định đã chốt, thay đổi đã làm, kết quả kiểm tra và việc tiếp theo. Cập nhật quyết định đã duyệt vào tài liệu đang quản lý nội dung đó. Chỉ tạo mẫu hoặc skill khi công việc đã lặp lại và quy trình đã ổn định.
6. Chỉ commit hoặc push khi người dùng yêu cầu.

Kế hoạch firmware hiện tại: [docs/firmware-v3-plan.md](docs/firmware-v3-plan.md). Quy tắc viết code app C#: [app/CLAUDE.md](app/CLAUDE.md).
