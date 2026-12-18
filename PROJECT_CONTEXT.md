# PROJECT CONTEXT — ĐỒ ÁN TỐT NGHIỆP SMART HOME AI & IoT

Tài liệu này lưu trữ toàn bộ ngữ cảnh hệ thống (System Context) của dự án, bao gồm đề bài Đồ án tốt nghiệp chính thức, nền tảng kế thừa từ Đồ án cơ sở ngành và định hướng kiến trúc phát triển.

---

## 1. Thông tin Sinh viên & Đề tài Đồ án Tốt nghiệp

- **Trường:** Đại học Điện Lực (EPU) — Khoa Điều khiển và Tự động hóa
- **Ngành:** Công nghệ Kỹ thuật Điều khiển và Tự động hóa
- **Sinh viên thực hiện:** Nguyễn Đan Trường
- **Mã số sinh viên:** `22810440315` (STT: 20)
- **Tên đề tài Đồ án tốt nghiệp:**
  > **Nhà thông minh xử lý nhận diện bằng khuôn mặt, điều khiển các thiết bị bằng giọng nói, tích hợp AI, có website hoặc app desktop điều khiển các thiết bị**

### Nội dung yêu cầu chính thức của Đề tài:
1. **Kiến trúc tổng thể:** Xây dựng kiến trúc nhà thông minh gồm nhận diện khuôn mặt, điều khiển bằng giọng nói, cảm biến môi trường/an ninh và các tải điện.
2. **Mô-đun AI & Phần mềm điều khiển:** Hoàn thiện mô-đun AI nhận diện, xử lý lệnh giọng nói và cơ chế phối hợp với bộ điều khiển; xây dựng website/app hiển thị trạng thái và điều khiển thiết bị.
3. **Mô hình thực nghiệm & Đánh giá AI:** Chế tạo mô hình thực nghiệm; đánh giá độ chính xác nhận diện, thời gian đáp ứng lệnh, khả năng xử lý người dùng không hợp lệ và các tình huống mất kết nối.
4. **Giám sát Internet, Phân quyền & Cơ chế an toàn:** Hoàn thiện chức năng giám sát/điều khiển từ xa qua Internet, lưu dữ liệu, cảnh báo và phân quyền người dùng; thiết lập cơ chế an toàn để lệnh từ xa không gây vận hành nguy hiểm.
5. **Kịch bản kiểm thử & Bàn giao:** Thực nghiệm theo các kịch bản làm việc, đánh giá chỉ tiêu kỹ thuật chính; bàn giao sơ đồ, chương trình nguồn, tham số, hướng dẫn vận hành và báo cáo kết quả.

---

## 2. Nền tảng kế thừa từ Đồ án Cơ sở ngành (Đã hoàn thành trước đó)

Trước khi bước vào Đồ án tốt nghiệp, hệ thống đã có nền tảng phần cứng và firmware từ **Đồ án cơ sở ngành** (*Đề tài: Nhà thông minh nhận diện bằng vân tay*):

### 2.1. Phần cứng hiện có (`ESP32-WROOM-32U 38 chân`)
| Nhóm chức năng | Thiết bị / Linh kiện | Chân kết nối ESP32 | Ghi chú hoạt động |
| :--- | :--- | :--- | :--- |
| **Cảm biến môi trường & An ninh** | Cảm biến nhiệt độ, độ ẩm `DHT11` | `GPIO 4` | Chu kỳ đọc 2 giây |
| | Cảm biến khí gas `MQ2` (Analog) | `GPIO 35` | Ngưỡng bật cảnh báo: `1800`, tắt: `1500` (bỏ qua 30s đầu làm nóng) |
| | Cảm biến chuyển động `PIR HC-SR501` | `GPIO 34` | Tự bật đèn hành lang 10s khi có người |
| **Công tắc cảm ứng tại chỗ** | Touch phòng khách (`TTP223`) | `GPIO 36` | Bật/tắt đèn phòng khách tại chỗ |
| | Touch phòng ngủ (`TTP223`) | `GPIO 39` | Bật/tắt đèn phòng ngủ tại chỗ |
| **Cơ cấu chấp hành (Tải điện & Cửa)** | Relay quạt hút thông gió | `GPIO 5` | Active-Low (`RELAY_ACTIVE_LOW = true`) |
| | Relay đèn phòng khách | `GPIO 18` | Active-Low |
| | Relay đèn hành lang | `GPIO 19` | Active-Low |
| | Relay đèn phòng ngủ | `GPIO 23` | Active-Low |
| | Động cơ `Servo SG90` mở cửa | `GPIO 2` | Góc đóng `0°`, góc mở `90°`, tự đóng sau 5s |
| | Còi báo động `Buzzer` | `GPIO 15` | Kêu khi có cảnh báo gas hoặc nhập sai quá 3 lần |
| **Xác thực tại cửa (Cũ)** | Cảm biến vân tay `AS608` (UART2) | `RX: GPIO 16`, `TX: GPIO 17` | Lưu/xóa/nhận diện vân tay |
| | Bàn phím ma trận `Keypad 4x4` | Hàng: `13, 12, 14, 27`<br>Cột: `26, 25, 33, 32` | Nhập PIN mở cửa và Master PIN (giá trị không ghi trong tài liệu) |
| **Hiển thị tại chỗ** | 2 màn hình `LCD 20x4 I2C` | `SDA: GPIO 21`, `SCL: GPIO 22` | `0x26` (Môi trường) & `0x27` (Trạng thái cửa) |

### 2.2. Những hạn chế của bản Đồ án cơ sở ngành cần nâng cấp ở ĐATN
- Mới chỉ dùng **vân tay + PIN** tại cửa, chưa có **AI Nhận diện khuôn mặt (Face Recognition)**.
- Mới điều khiển qua **Blynk có sẵn**, chưa có **Website / App Desktop riêng** có cơ sở dữ liệu, lịch sử sự kiện và **phân quyền người dùng (Admin / Thành viên / Khách)**.
- Chưa có **Điều khiển bằng giọng nói tích hợp AI (Voice Control & AI Assistant)**.

---

## 3. Định hướng Kiến trúc Nâng cấp cho Đồ án Tốt nghiệp

Kiến trúc MQTT đã được triển khai trong sketch ESP32 V3.0-S6c và app C#. Các mốc thiết kế và phạm vi kiểm chứng xem ở [CLAUDE.md mục 0](CLAUDE.md#0-trạng-thái-và-việc-tiếp-theo) và [kế hoạch V3.0 ngày 08/12/2026](docs/firmware-v3-plan.md). [Đặc tả chức năng](%C4%90%E1%BA%B7c%20t%E1%BA%A3%20ch%E1%BB%A9c%20n%C4%83ng%20%E2%80%93%20Nh%C3%A0%20th%C3%B4ng%20minh%20%28App%20desktop%20C%23%20%2B%20ESP32%29.md) mô tả quyền, giao diện và các kịch bản thực nghiệm.

### Khối 1. Điều khiển và chấp hành trên ESP32

- Giữ phần cứng, keypad, vân tay, PIR, nút chạm, LCD và xử lý gas tại chỗ.
- ESP32 V3.0-S6c dùng MQTT qua Mosquitto trên laptop để nhận lệnh đèn, quạt, cửa, đổi PIN và gửi lại trạng thái, số đo môi trường, cảnh báo gas hoặc xác thực sai nhiều lần. App C# gửi và nhận qua cùng broker. [Hướng dẫn firmware](firmware/README.md)
- Khi mất kết nối tới laptop, ESP32 vẫn xử lý gas và vận hành các chức năng tại chỗ.

### Khối 2. Nhận diện khuôn mặt

- Webcam USB nối vào laptop. App C# nhận diện, kiểm tra quyền mở cửa rồi gửi yêu cầu qua bộ điều phối.
- Khi phát hiện người lạ, app ghi cảnh báo và lịch sử, không lưu ảnh người lạ.
- Ảnh đăng ký lưu theo tên đăng nhập ở `data/faces/<tên đăng nhập>/`.

### Khối 3. Điều khiển bằng giọng nói

- App thu tiếng Việt từ micro laptop, chuyển thành văn bản bằng Zipformer (sherpa-onnx) và xử lý bằng từ khóa khi ngoại tuyến.
- Hỗ trợ điều khiển đèn, quạt và đọc thông tin cảm biến. Chức năng mở cửa dùng các phương thức xác thực riêng.

### Khối 4. App C#, lưu trữ và truy cập từ xa

- App desktop trên laptop hiển thị trạng thái, phân quyền Admin/Thành viên/Khách và lưu dữ liệu vào SQLite.
- Blynk nhận lệnh từ điện thoại hoặc trình duyệt. App C# gửi lệnh qua Mosquitto và phản chiếu trạng thái ESP32 lên Blynk.
- ESP32 ưu tiên quạt hút khi có cảnh báo gas và từ chối lệnh mở cửa khi đang khóa tạm. Nút mở cửa trên app yêu cầu xác thực lại bằng mật khẩu tài khoản. Lệnh mở cửa qua MQTT vẫn chịu kiểm tra hạn lệnh và khóa tạm.

---

## 4. Cấu trúc Thư mục Dự án

Cây thư mục hiện tại được duy trì tại [README chính](README.md#cấu-trúc-thư-mục-dự-án). Xem [Tài liệu dự án](README.md#tài-liệu-dự-án) để mở các tài liệu trong repo.

`firmware/` chứa sketch ESP32, `app/` chứa ứng dụng C# và bộ test, còn `docs/` chứa tài liệu dự án. Báo cáo đồ án cơ sở ngành nằm trong `docs/course-project/`.
