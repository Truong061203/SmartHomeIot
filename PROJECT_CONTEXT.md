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
| | Bàn phím ma trận `Keypad 4x4` | Hàng: `13, 12, 14, 27`<br>Cột: `26, 25, 33, 32` | Nhập PIN mở cửa (`123`), Master PIN (`9999`) |
| **Hiển thị tại chỗ** | 2 màn hình `LCD 20x4 I2C` | `SDA: GPIO 21`, `SCL: GPIO 22` | `0x26` (Môi trường) & `0x27` (Trạng thái cửa) |

### 2.2. Những hạn chế của bản Đồ án cơ sở ngành cần nâng cấp ở ĐATN
- Mới chỉ dùng **vân tay + PIN** tại cửa, chưa có **AI Nhận diện khuôn mặt (Face Recognition)**.
- Mới điều khiển qua **Blynk có sẵn**, chưa có **Website / App Desktop riêng** có cơ sở dữ liệu, lịch sử sự kiện và **phân quyền người dùng (Admin / Member / Guest)**.
- Chưa có **Điều khiển bằng giọng nói tích hợp AI (Voice Control & AI Assistant)**.

---

## 3. Định hướng Kiến trúc Nâng cấp cho Đồ án Tốt nghiệp

Các khối AI và ứng dụng dưới đây là kế hoạch phát triển. Chỉ tạo thư mục cho từng phần khi bắt đầu triển khai.

Để đáp ứng đầy đủ 5 yêu cầu của đề tài Đồ án tốt nghiệp mà vẫn tận dụng tối đa mạch ESP32 sẵn có, hệ thống được chia thành 4 khối phối hợp chặt chẽ:

### Khối 1: Bộ điều khiển trung tâm & Chấp hành (`firmware/SmartHome_ESP32`)
- Giữ nguyên toàn bộ kết nối cảm biến (`DHT11`, `MQ2`, `PIR`), công tắc `Touch`, `Keypad`, `AS608`, `2 LCD I2C`, `Servo` và `4 Relay`.
- Bổ sung giao thức giao tiếp hai chiều (qua **MQTT / WebSocket / HTTP REST API**) với Server trung tâm:
  - Gửi liên tục dữ liệu nhiệt độ, độ ẩm, nồng độ khí gas, trạng thái cửa, trạng thái 4 tải điện và sự kiện mở cửa/cảnh báo lên Server.
  - Nhận lệnh điều khiển từ **Website/App**, **Mô-đun Nhận diện khuôn mặt** và **Mô-đun Giọng nói AI**.
  - **Xử lý mất kết nối (Offline Fallback):** Khi mất WiFi/Server, ESP32 tự động chuyển sang chế độ hoạt động độc lập (vẫn mở cửa bằng PIN/vân tay, vẫn bật/tắt đèn bằng nút cảm ứng/PIR, vẫn tự động hú còi và bật quạt hút khi rò rỉ khí gas).

### Khối 2: Mô-đun AI Nhận diện khuôn mặt (dự kiến)
- Sử dụng Camera (Webcam kết nối máy tính/Server hoặc ESP32-CAM) đặt tại khu vực cửa.
- Phát hiện và nhận diện khuôn mặt theo thời gian thực:
  - **Người dùng hợp lệ:** Gửi lệnh mở cửa xuống ESP32, ghi log thời gian + tên người dùng + độ tin cậy (%) + thời gian xử lý (ms) vào Database.
  - **Người dùng không hợp lệ (Người lạ):** Không mở cửa, chụp ảnh lưu vào lịch sử cảnh báo, phát cảnh báo lên Website/App và kích hoạt còi nếu cố tình truy cập trái phép.

### Khối 3: Mô-đun Điều khiển Giọng nói & AI (dự kiến)
- Thu âm giọng nói tiếng Việt từ micro trên Website/App.
- Chuyển giọng nói thành văn bản (Speech-to-Text) và dùng mô hình AI / NLP phân tích ý định (Intent Parsing):
  - Hỗ trợ lệnh tự nhiên (ví dụ: *"Bật đèn phòng khách"*, *"Mở cửa giúp tôi"*, *"Nhiệt độ trong nhà hiện tại bao nhiêu?"*, *"Tắt hết đèn"*).
  - Đo và hiển thị **thời gian đáp ứng lệnh (Response Latency)** để phục vụ đánh giá thực nghiệm trong báo cáo.

### Khối 4: Website / App Điều khiển, Lưu trữ & Cơ chế An toàn (dự kiến)
- **Giao diện Dashboard:** Hiển thị trực quan thông số cảm biến theo thời gian thực, biểu đồ lịch sử nhiệt độ/độ ẩm/khí gas, luồng camera nhận diện khuôn mặt, nút điều khiển giọng nói và bảng công tắc thiết bị.
- **Phân quyền người dùng (RBAC):**
  - `Admin` (Chủ nhà): Toàn quyền điều khiển, đăng ký/xóa khuôn mặt, quản lý tài khoản, cấu hình ngưỡng an toàn, xem toàn bộ nhật ký.
  - `Member` (Thành viên): Điều khiển đèn/quạt, xem trạng thái môi trường, bị giới hạn quyền quản trị hệ thống/cửa khi khóa an ninh.
- **Cơ chế an toàn vận hành (Safety Interlock):**
  - Khi nồng độ khí gas `MQ2` vượt ngưỡng nguy hiểm: Hệ thống tự động cưỡng bức bật quạt hút thông gió, **khóa (chặn) các lệnh từ xa** cố tình tắt quạt hút hoặc bật các tải điện có nguy cơ phát sinh tia lửa cho đến khi khí gas về ngưỡng an toàn.
  - Mở cửa từ xa qua Internet/giọng nói yêu cầu xác nhận quyền hoặc mã bảo mật để tránh bấm nhầm/ra lệnh nhầm gây mất an ninh.

---

## 4. Cấu trúc Thư mục Dự án

Cây thư mục hiện tại được duy trì tại [README chính](README.md#cấu-trúc-thư-mục-dự-án). Mục lục tài liệu và quy ước đặt tên nằm tại [docs/README.md](docs/README.md).

Hiện chỉ giữ hai nhóm nội dung: `firmware/` chứa chương trình ESP32, `docs/` chứa tài liệu. Tài liệu đồ án cơ sở ngành nằm trong `docs/course-project/`.

Các thư mục AI, web, phần cứng, báo cáo tốt nghiệp và datasheet sẽ được bổ sung khi có mã nguồn hoặc tài liệu tương ứng. Không tạo sẵn thư mục trống.
