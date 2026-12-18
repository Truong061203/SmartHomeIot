# Đồ án tốt nghiệp – Nhà thông minh nhận diện khuôn mặt, điều khiển giọng nói, tích hợp AI

Oct 23, 2026 · @truongnd

## 1. Thông tin đề tài

| Mục | Nội dung |
| --- | --- |
| Mã số sinh viên | 22810440315 |
| Họ và tên | NGUYỄN ĐAN TRƯỜNG |
| Tên đề tài | Nhà thông minh xử lý nhận diện bằng khuôn mặt, điều khiển các thiết bị bằng giọng nói, tích hợp AI, có website hoặc app desktop điều khiển các thiết bị |
| Loại sản phẩm | Mô hình nhà thông minh thực nghiệm (phần cứng) + phần mềm AI + website/app desktop giám sát, điều khiển |

## 2. Nhiệm vụ được giao (nguyên văn)

1. Xây dựng kiến trúc nhà thông minh gồm nhận diện khuôn mặt, điều khiển bằng giọng nói, cảm biến môi trường/an ninh và các tải điện.
2. Hoàn thiện mô-đun AI nhận diện, xử lý lệnh giọng nói và cơ chế phối hợp với bộ điều khiển; xây dựng website/app hiển thị trạng thái và điều khiển thiết bị.
3. Chế tạo mô hình thực nghiệm; đánh giá độ chính xác nhận diện, thời gian đáp ứng lệnh, khả năng xử lý người dùng không hợp lệ và các tình huống mất kết nối.
4. Hoàn thiện chức năng giám sát/điều khiển từ xa qua Internet, lưu dữ liệu, cảnh báo và phân quyền người dùng; thiết lập cơ chế an toàn để lệnh từ xa không gây vận hành nguy hiểm.
5. Thực nghiệm theo các kịch bản làm việc, đánh giá chỉ tiêu kỹ thuật chính; bàn giao sơ đồ, chương trình nguồn, tham số, hướng dẫn vận hành và báo cáo kết quả.

## 3. Giải thích từng nhiệm vụ

### Nhiệm vụ 1 – Kiến trúc hệ thống

Bạn phải thiết kế "bức tranh tổng" trước khi làm: hệ thống có những khối nào, nối với nhau bằng gì. Gồm 4 nhóm chức năng:

- **Nhận diện khuôn mặt**: camera ở cửa, xác định ai đang đứng trước cửa → mở khóa hoặc cảnh báo.
- **Điều khiển giọng nói**: micro thu lệnh ("bật đèn phòng khách") → AI hiểu → bật thiết bị.
- **Cảm biến môi trường/an ninh**: nhiệt độ, độ ẩm, khí gas, khói, chuyển động (PIR), cảm biến cửa…
- **Tải điện**: đèn, quạt, khóa điện từ, còi, rèm… đóng/cắt qua relay.

**Sản phẩm cần có**: sơ đồ khối, sơ đồ kết nối phần cứng, sơ đồ luồng dữ liệu (xem mục 4–5).

### Nhiệm vụ 2 – AI + bộ điều khiển + giao diện

- **Mô-đun AI nhận diện khuôn mặt**: phát hiện mặt → trích đặc trưng → so khớp với danh sách người đã đăng ký → trả về tên + độ tin cậy.
- **Mô-đun xử lý giọng nói** dùng Zipformer-vi int8 qua Sherpa-ONNX để chuyển tiếng Việt thành chữ offline, sau đó phân tích hành động, thiết bị và vị trí.
- **Cơ chế phối hợp với bộ điều khiển**. App C# trên laptop gửi lệnh qua Mosquitto, còn firmware ESP32 V3.0-S6c thực thi và báo trạng thái qua MQTT.
- **Website/app desktop**: hiển thị trạng thái thiết bị, giá trị cảm biến, nút điều khiển, lịch sử ra vào.

### Nhiệm vụ 3 – Mô hình thực nghiệm và đánh giá

Làm mô hình nhà thật (mica/gỗ), lắp phần cứng, rồi **đo đạc có số liệu**: nhận diện đúng bao nhiêu %, lệnh mất bao lâu mới chạy, người lạ có bị chặn không, rút mạng thì hệ thống phản ứng thế nào.

### Nhiệm vụ 4 – Từ xa, dữ liệu, cảnh báo, phân quyền, an toàn

- **Từ xa qua Internet**: đi ra ngoài vẫn xem và điều khiển được.
- **Lưu dữ liệu**: lịch sử ra vào, giá trị cảm biến, nhật ký lệnh.
- **Cảnh báo**: người lạ, gas/khói, cửa mở bất thường → thông báo lên web/app (có thể thêm Telegram/email).
- **Phân quyền**: chủ nhà, thành viên, khách có quyền khác nhau.
- **An toàn lệnh từ xa**: đây là điểm hội đồng hay hỏi — lệnh từ xa không được làm thiết bị chạy nguy hiểm (xem mục 6).

### Nhiệm vụ 5 – Thực nghiệm theo kịch bản và bàn giao

Chạy các kịch bản cụ thể (mục 8), ghi kết quả vào bảng, rồi bàn giao đầy đủ: sơ đồ, code nguồn, tham số cấu hình, hướng dẫn vận hành, báo cáo.

## 4. Kiến trúc tổng thể (đề xuất)

Kiến trúc của bản triển khai hiện tại gồm app C# và Mosquitto trên laptop, ESP32 trong mạng nội bộ và dashboard Blynk để truy cập từ xa.

```mermaid
flowchart TB
  UI["Điện thoại / trình duyệt"] <--> CLOUD["Blynk Cloud"]
  subgraph HUB["Laptop"]
    APP["App desktop C# WPF"]
    DB[("SQLite")]
    FACE["Nhận diện khuôn mặt"]
    VOICE["Zipformer và bộ hiểu lệnh"]
    RULE["Bộ điều phối và kiểm tra an toàn"]
    BRK["Mosquitto"]
  end
  subgraph DEV["Tầng thiết bị (ESP32)"]
    ESP["ESP32 V3.0-S6c"]
    SEN["Cảm biến, keypad và vân tay"]
    ACT["Relay đèn/quạt, servo cửa và còi"]
    SEN --> ESP --> ACT
  end
  CAM["Camera"] --> FACE
  MIC["Micro"] --> VOICE
  FACE --> RULE
  VOICE --> RULE
  APP <--> DB
  APP <--> RULE
  CLOUD <-->|HTTPS| APP
  RULE <--> BRK
  BRK <-->|MQTT| ESP
```

| Khối | Vai trò | Công nghệ triển khai |
| --- | --- | --- |
| Thiết bị | Đọc cảm biến, điều khiển relay và servo, báo trạng thái | ESP32, DHT11, MQ-2, PIR, keypad, AS608 |
| Xử lý trung tâm | Nhận diện khuôn mặt và giọng nói, phân quyền, điều phối lệnh, lưu lịch sử | Laptop Windows, C# WPF, InsightFace, Zipformer qua Sherpa-ONNX, SQLite |
| Giao tiếp nội bộ | Chuyển lệnh và trạng thái giữa app và ESP32 | MQTT qua Mosquitto trên laptop |
| Giao diện từ xa | Điều khiển và xem trạng thái đã được app đồng bộ | Blynk Cloud qua HTTPS |

## 5. Các luồng xử lý chính

### 5.1. Luồng nhận diện khuôn mặt mở cửa

```mermaid
flowchart TD
  A["Có người trước cửa (PIR/camera phát hiện)"] --> B["Chụp khung hình"]
  B --> C["Phát hiện khuôn mặt"]
  C -->|Không thấy mặt| B
  C --> D["Trích đặc trưng, so khớp CSDL khuôn mặt"]
  D --> E{"Độ tin cậy ≥ ngưỡng?"}
  E -->|Có| F{"Người này có quyền mở cửa?"}
  F -->|Có| G["Gửi lệnh mở khóa → ESP32"]
  G --> H["Ghi log ra vào + thông báo lên web/app"]
  F -->|Không| I["Từ chối, ghi log"]
  E -->|Không| J["Đếm số lần thất bại"]
  J -->|Dưới N lần| B
  J -->|Quá N lần| K["Người lạ: chụp ảnh, bật còi/cảnh báo, gửi thông báo"]
```

**Giải thích**: hệ thống không mở cửa chỉ vì "thấy mặt", mà phải qua 2 bước: nhận ra là ai (ngưỡng tin cậy) và người đó có quyền không (phân quyền). Người lạ thử nhiều lần sẽ kích hoạt cảnh báo — đây chính là phần "xử lý người dùng không hợp lệ" trong nhiệm vụ 3. Nên bổ sung chống giả mạo bằng ảnh (liveness: yêu cầu chớp mắt/quay đầu) nếu có thời gian.

### 5.2. Luồng điều khiển bằng giọng nói

```mermaid
sequenceDiagram
  participant U as Người dùng
  participant M as Micro + AI giọng nói
  participant R as Bộ điều phối + lớp an toàn
  participant B as MQTT Broker
  participant E as ESP32 + relay
  U->>M: Bấm mic và nói "bật đèn phòng khách"
  M->>M: Zipformer chuyển giọng nói thành chữ
  M->>M: Phân tích ý định: hành động=bật, thiết bị=đèn, phòng=khách
  M->>R: Lệnh có cấu trúc
  R->>R: Kiểm tra quyền + quy tắc an toàn
  R->>B: publish home/den/phongkhach/set = ON
  B->>E: Chuyển lệnh
  E->>E: Đóng relay
  E->>B: publish home/den/phongkhach/state = ON
  B->>R: Xác nhận
  R->>U: Hiển thị ESP32 đã xác nhận, loa đọc "Đã gửi lệnh"
```

Zipformer nhận dạng tiếng nói, còn bộ hiểu lệnh phân tích câu và hỏi lại khi thiếu thông tin. App hiển thị thiết bị đã bật khi ESP32 xác nhận. [Hướng dẫn giọng nói](docs/huong-dan-giong-noi.md)

### 5.3. Luồng điều khiển trên app C# và qua Blynk

```mermaid
flowchart TD
  A["Người dùng đăng nhập app C#"] --> B{"Xác thực OK?"}
  B -->|Không| X["Từ chối"]
  B -->|Có| C["Bấm điều khiển thiết bị"]
  C --> D["App kiểm tra phân quyền"]
  D -->|Không đủ quyền| X
  D --> E{"Bấm nút Mở cửa trên app?"}
  E -->|Có| F["Xác thực lại bằng mật khẩu tài khoản"]
  E -->|Không| G["Kiểm tra quy tắc an toàn"]
  F -->|Đúng mật khẩu| G
  F -->|Sai mật khẩu| X
  L["Lệnh Blynk qua HTTPS"] --> G
  G -->|Vi phạm| Y["Chặn lệnh + báo lý do"]
  G -->|Hợp lệ| H["Gửi lệnh qua MQTT"]
  H --> I{"ESP32 phản hồi trong thời gian chờ?"}
  I -->|Có| J["Cập nhật trạng thái lên giao diện + ghi log"]
  I -->|Không| K["Báo chưa có xác nhận từ ESP32"]
```

### 5.4. Luồng cảm biến và cảnh báo

```mermaid
flowchart LR
  S["ESP32 đọc cảm biến định kỳ"] --> P["Gửi giá trị lên broker"]
  P --> L["Lưu CSDL + hiển thị biểu đồ"]
  P --> T{"Vượt ngưỡng / sự kiện bất thường?"}
  T -->|Không| S
  T -->|Có| A1["Xử lý tại chỗ: bật còi, quạt hút, ngắt tải liên quan"]
  A1 --> A2["Gửi cảnh báo lên web/app (Telegram/email)"]
  A2 --> A3["Ghi nhật ký sự cố"]
```

**Giải thích**: phản ứng an toàn (bật còi, ngắt tải khi có gas) nên chạy ngay trên ESP32, không phụ thuộc Internet hay server — để khi mất mạng vẫn an toàn.

### 5.5. Luồng xử lý mất kết nối

```mermaid
flowchart TD
  H["Heartbeat định kỳ giữa ESP32 – trung tâm – server"] --> Q{"Mất kết nối ở đâu?"}
  Q -->|Mất Internet| N1["Trung tâm chạy chế độ cục bộ: khuôn mặt, giọng nói vẫn hoạt động; lưu log tạm"]
  N1 --> N2["Có mạng lại → đồng bộ log, trạng thái lên server"]
  Q -->|ESP32 mất kết nối với trung tâm| D1["ESP32 về trạng thái an toàn mặc định (vd: giữ khóa đóng, tắt tải nguy hiểm)"]
  D1 --> D2["Giao diện hiển thị thiết bị offline"]
  D2 --> D3["Tự kết nối lại, đọc lại trạng thái thật"]
  Q -->|Lệnh từ xa bị trễ| C1["Lệnh quá hạn → hủy, không thực thi muộn"]
```

## 6. Cơ chế an toàn cho lệnh từ xa

Đây là yêu cầu riêng của nhiệm vụ 4, nên trình bày thành một mục rõ trong báo cáo:

- **Đường kết nối**. App xác thực tài khoản tại chỗ, dùng HTTPS để kết nối Blynk và MQTT qua Mosquitto trên mạng nội bộ để giao tiếp với ESP32.
- **Phân quyền theo thiết bị**: không phải ai cũng được điều khiển khóa cửa hay thiết bị công suất lớn.
- **Xác nhận mở cửa**. Nút Mở cửa trên app yêu cầu mật khẩu tài khoản. PIN cửa dùng ở keypad và quy trình đổi PIN. Lệnh V0 trên Blynk đi qua bộ điều phối rồi chịu kiểm tra hạn lệnh và khóa tạm trên ESP32.
- **Hạn lệnh mở cửa**. App gửi `cmd`, `by` và `ts` qua `home/cua/set`. Khi `ts` lệch quá 10 giây so với giờ NTP trên mạch, ESP32 trả `TRE` qua `home/cua/ketqua`. Trạng thái cửa được phát ở `home/cua/state`. [Bảng topic MQTT](README.md#topic-mqtt-s6bs6c)
- **Khóa liên động (interlock)**: ví dụ có cảnh báo gas thì cấm bật thiết bị sinh nhiệt; không bật một tải quá thời gian tối đa.
- **Trạng thái an toàn mặc định (fail-safe)**: mất kết nối hoặc khởi động lại → thiết bị về trạng thái an toàn, không tự khôi phục trạng thái "đang bật" của tải nguy hiểm.
- **Giới hạn tần suất**: chống bấm liên tục làm relay đóng/cắt dồn dập.
- **Ưu tiên điều khiển tại chỗ**: công tắc vật lý luôn thắng lệnh từ xa.
- **Ghi nhật ký mọi lệnh**: ai, lúc nào, từ đâu, kết quả.

## 7. Phân quyền người dùng (gợi ý)

| Quyền | Chủ nhà (Admin) | Thành viên | Khách |
| --- | --- | --- | --- |
| Xem trạng thái, cảm biến | ✔ | ✔ | Giới hạn |
| Điều khiển đèn, quạt | ✔ | ✔ | Theo phòng được cấp |
| Mở khóa cửa từ xa | ✔ | Tùy cấp | ✘ |
| Đăng ký/xóa khuôn mặt | ✔ | ✘ | ✘ |
| Quản lý tài khoản, ngưỡng cảnh báo | ✔ | ✘ | ✘ |
| Xem lịch sử ra vào | ✔ | Của bản thân | ✘ |

## 8. Chỉ tiêu và kịch bản thực nghiệm

### Chỉ tiêu cần đo

| Chỉ tiêu | Cách đo | Mục tiêu (bạn và GVHD chốt) |
| --- | --- | --- |
| Độ chính xác nhận diện | Số lần nhận đúng / tổng số lần thử, với nhiều người, nhiều điều kiện ánh sáng, góc mặt |  |
| Tỷ lệ nhận nhầm người lạ (FAR) | Người chưa đăng ký bị nhận thành người quen |  |
| Tỷ lệ từ chối nhầm (FRR) | Người đã đăng ký bị từ chối |  |
| Độ chính xác lệnh giọng nói | Số lệnh hiểu đúng / tổng số lệnh, có/không có tiếng ồn |  |
| Thời gian đáp ứng khuôn mặt → mở cửa | Đo từ lúc đứng trước camera đến lúc khóa mở |  |
| Thời gian đáp ứng giọng nói → thiết bị | Từ lúc nói xong đến lúc relay đóng |  |
| Thời gian đáp ứng lệnh web/app | Nội mạng và qua Internet |  |
| Xử lý người không hợp lệ | Ảnh in, ảnh trên điện thoại, người lạ |  |
| Mất kết nối | Thời gian phát hiện offline, thời gian kết nối lại, có đúng trạng thái an toàn không |  |

### Kịch bản thực nghiệm

1. **Chủ nhà về nhà**: nhận diện → mở cửa → bật đèn tự động → ghi log.
2. **Người lạ đứng trước cửa**: từ chối nhiều lần → chụp ảnh, cảnh báo về app.
3. **Giả mạo bằng ảnh**: đưa ảnh in/điện thoại trước camera.
4. **Điều khiển giọng nói**: chuỗi lệnh bật/tắt nhiều thiết bị, có và không có tiếng ồn.
5. **Điều khiển từ xa qua Internet**: dùng 4G ở ngoài để bật/tắt, xem trạng thái.
6. **Tài khoản khách cố mở cửa**: hệ thống phải chặn.
7. **Rò rỉ gas/khói** (mô phỏng): còi kêu, ngắt tải, cảnh báo — kể cả khi đã rút mạng Internet.
8. **Rút mạng Internet**: hệ thống cục bộ vẫn chạy, có mạng lại thì đồng bộ.
9. **Ngắt nguồn/rút Wi-Fi ESP32**: thiết bị về trạng thái an toàn, giao diện báo offline.
10. **Lệnh từ xa bị trễ**: lệnh quá hạn không được thực thi.

Mỗi kịch bản nên ghi: điều kiện, số lần thử, kết quả, thời gian, nhận xét — đưa thẳng vào chương thực nghiệm của báo cáo.

## 9. Danh mục bàn giao

- [ ] Sơ đồ khối hệ thống, sơ đồ nguyên lý/đấu nối phần cứng, sơ đồ luồng (mục 4–5)
- [ ] Mô hình nhà thông minh thực nghiệm
- [ ] Chương trình nguồn: firmware ESP32, mô-đun AI, backend, website/app desktop
- [ ] Bảng tham số: ngưỡng nhận diện, ngưỡng cảm biến, chủ đề MQTT, cấu hình mạng, thời gian chờ
- [ ] Hướng dẫn cài đặt và vận hành (đăng ký khuôn mặt, thêm người dùng, xử lý sự cố)
- [ ] Báo cáo kết quả thực nghiệm và báo cáo đồ án

## 10. Thứ tự làm gợi ý

1. Chốt kiến trúc, danh sách thiết bị, mua linh kiện.
2. Làm firmware ESP32 + MQTT: điều khiển relay, đọc cảm biến (nền móng cho mọi thứ).
3. Mô-đun nhận diện khuôn mặt trên máy trung tâm.
4. Mô-đun giọng nói.
5. Backend + CSDL + phân quyền, rồi website/app.
6. Lớp an toàn, cảnh báo, xử lý mất kết nối.
7. Lắp mô hình, chạy kịch bản thực nghiệm, ghi số liệu.
8. Viết báo cáo, hoàn thiện hồ sơ bàn giao.
