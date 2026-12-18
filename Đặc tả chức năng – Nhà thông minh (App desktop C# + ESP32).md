# Đặc tả chức năng – Nhà thông minh (App desktop C# + ESP32)

Nov 19, 2026 · @truongnd

Cập nhật theo [kế hoạch V3.0 ngày 08/12/2026](docs/firmware-v3-plan.md).

## 1. Tổng quan hệ thống

Hệ thống gồm **3 phần**: app desktop C# trên laptop là bộ não (nhận diện khuôn mặt, giọng nói, quyết định, lưu dữ liệu, giao diện); ESP32 là bàn tay (relay, servo, cảm biến, vân tay/PIN, LCD); MQTT là đường truyền tin giữa hai bên. Tài liệu này liệt kê mọi chức năng để hình dung hệ thống làm được gì, ai dùng, chạy ở đâu.

```mermaid
flowchart LR
  subgraph LAP["Laptop tại nhà"]
    CAM["Webcam"] --> APP
    MIC["Micro"] --> APP
    APP["App C#: nhận diện mặt, giọng nói, bộ điều phối + an toàn, SQLite, giao diện"]
    MOS["Mosquitto (broker cục bộ)"]
    APP <--> MOS
  end
  ESP["ESP32 V3.0: relay, servo cửa, cảm biến, vân tay/PIN, LCD, còi"] <--> MOS
  APP <-->|HTTPS| BLYNK["Blynk Cloud"]
  BLYNK <--> REMOTE["Dashboard Blynk trên điện thoại hoặc trình duyệt"]
```

App C# và ESP32 trao đổi qua Mosquitto trên laptop. App nhận lệnh từ dashboard Blynk và phản chiếu trạng thái ESP32 lên dashboard. Khi mất Internet, các chức năng trong nhà tiếp tục hoạt động nếu laptop, mạng nội bộ và ESP32 vẫn kết nối.

**Ba nguyên tắc xuyên suốt:**

1. Mọi lệnh (khuôn mặt, giọng nói, nút bấm, từ xa) đều qua **cùng một bộ điều phối** áp dụng quyền và quy tắc an toàn theo nguồn lệnh rồi mới gửi xuống ESP32. Quy tắc riêng của nút V0 được ghi ở mục 4.8.
2. App chỉ hiển thị **trạng thái thật** do ESP32 báo lại, không tự giả định lệnh đã thành công.
3. An toàn tại chỗ (gas → còi + quạt hút, vân tay/PIN mở cửa, cửa tự đóng) chạy **ngay trên ESP32**, không phụ thuộc laptop hay Internet.

**Ngoài phạm vi:** website, ESP32 thứ 2, Telegram/email, PCB đặt in.

## 2. Người dùng và phân quyền

Có 3 vai trò đăng nhập app; riêng quyền mở cửa bằng khuôn mặt gán theo từng người, nên một người có thể được mở cửa bằng mặt mà không cần tài khoản app.

| Quyền | Admin (chủ nhà) | Thành viên | Khách |
| --- | --- | --- | --- |
| Xem trạng thái thiết bị, cảm biến | Có | Có | Có |
| Bật/tắt đèn, quạt | Có | Có | Chỉ đèn phòng khách |
| Mở cửa bằng nút trên app (xác thực lại bằng mật khẩu tài khoản) | Có | Có | Không |
| Ra lệnh giọng nói | Có | Có | Không |
| Xem cảnh báo | Có | Có | Không |
| Xem lịch sử ra vào | Tất cả | Của bản thân | Không |
| Đăng ký / xóa khuôn mặt | Có | Không | Không |
| Quản lý tài khoản | Có | Không | Không |
| Cài đặt (ngưỡng, broker, thời gian chờ) | Có | Không | Không |

Quyền truy cập dashboard từ xa do Blynk quản lý.

Tại cửa (trên ESP32) vẫn giữ cách cũ: vân tay và PIN cho mọi người đã đăng ký, menu Admin bằng Master PIN.

## 3. Danh sách toàn bộ chức năng

Bảng liệt kê **41 chức năng** trong 9 phân hệ, gồm phần kế thừa từ đồ án chuyên ngành (ĐACN) và phần dự kiến cho V3.0. Các mã chức năng được giữ để đối chiếu với kịch bản thực nghiệm. Xem [thứ tự triển khai](docs/firmware-v3-plan.md#5-thứ-tự-triển-khai) để theo dõi mốc S6a–S6e.

| Mã | Chức năng | Chạy ở | Nguồn |
| --- | --- | --- | --- |
| TB01 | Bật/tắt 3 đèn + quạt hút qua relay theo lệnh, báo trạng thái thật | ESP32 | Có sẵn + MQTT mới |
| TB02 | Mở cửa servo theo lệnh, tự đóng sau 5 s, bỏ lệnh đến trễ | ESP32 | Có sẵn + mới |
| TB03 | Mở cửa bằng vân tay AS608 hoặc PIN keypad (dự phòng) | ESP32 | Có sẵn |
| TB04 | Sai 3 lần → khóa tạm 10 s + còi + gửi cảnh báo đột nhập | ESP32 | Có sẵn + MQTT mới |
| TB05 | Menu Admin tại cửa: thêm/xóa vân tay, đổi PIN, đếm vân tay | ESP32 | Có sẵn |
| TB06 | Đo nhiệt độ, độ ẩm, gas và gửi lên mỗi 5 s | ESP32 | Có sẵn + MQTT mới |
| TB07 | Gas An toàn → Cảnh báo → Thông gió: còi + quạt hút tại chỗ | ESP32 | Có sẵn |
| TB08 | PIR bật đèn hành lang 10 s | ESP32 | Có sẵn |
| TB09 | Nút chạm bật/tắt đèn phòng khách, phòng ngủ | ESP32 | Có sẵn |
| TB10 | 2 màn LCD: môi trường và cửa | ESP32 | Có sẵn |
| TB11 | Báo online/offline, tự kết nối lại | ESP32 | Mới |
| TB12 | Khởi động: tắt hết relay, cửa đóng | ESP32 | Có sẵn |
| CD01 | Hiển thị camera, khung mặt, tên + độ giống | App | Mới |
| CD02 | Nhận diện đúng + có quyền → mở cửa | App | Mới |
| CD03 | Người lạ → từ chối, cảnh báo, ghi log (không lưu ảnh) | App | Mới |
| CD04 | Chống giả mạo bằng ảnh (chớp mắt) | App | Mới, nếu kịp |
| QL01 | Đăng nhập / đăng xuất | App | Mới |
| QL02 | Quản lý tài khoản và vai trò | App | Mới |
| QL03 | Đăng ký khuôn mặt, gán quyền mở cửa | App | Mới |
| QL04 | Xóa / đăng ký lại khuôn mặt | App | Mới |
| QL05 | Cài đặt: ngưỡng nhận diện, thời gian chờ, broker MQTT của app và token Blynk. Cấu hình Wi-Fi/MQTT cho ESP32 qua USB là phần dự kiến | App | Mới |
| DK01 | Bảng trạng thái thiết bị realtime + ESP32 online/offline | App | Mới |
| DK02 | Nút bật/tắt đèn, quạt; nút mở cửa xác thực lại bằng mật khẩu tài khoản | App | Mới |
| DK03 | Nhiệt độ, độ ẩm, gas + biểu đồ | App | Mới |
| GN01 | Bấm giữ để nói → chuyển giọng nói tiếng Việt thành chữ | App | Mới |
| GN02 | Hiểu lệnh bằng từ khóa (chạy offline) | App | Mới |
| GN04 | Phản hồi bằng chữ, bằng giọng nói nếu kịp | App | Mới |
| CB01 | Popup + âm báo: gas, đột nhập, người lạ, ESP32 offline | App | Mới |
| CB02 | Danh sách cảnh báo, đánh dấu đã xem | App | Mới |
| LS01 | Lịch sử ra vào (mặt, vân tay, PIN, từ xa) | App | Mới |
| LS02 | Nhật ký lệnh (ai, nguồn, kết quả, lý do bị chặn) | App | Mới |
| LS03 | Lưu dữ liệu cảm biến theo thời gian | App | Mới |
| AT01 | Điều khiển từ xa qua dashboard Blynk và app C# tại nhà | App + cloud | Mới |
| AT02 | Bộ điều phối: mọi lệnh kiểm tra quyền trước khi gửi | App | Mới |
| AT03 | Mở cửa bằng nút trên app phải nhập lại mật khẩu tài khoản của người bấm | App | Mới |
| AT04 | Lệnh mở cửa có thời điểm gửi. ESP32 từ chối nếu lệch giờ NTP quá 10 giây | App + ESP32 | Mới |
| AT05 | Khóa liên động: đang cảnh báo gas không cho tắt quạt hút; đang khóa tạm không cho mở cửa | App + ESP32 | Một phần có sẵn |
| AT06 | Giới hạn tần suất lệnh | App | Mới |
| MK01 | Mất Internet: mọi chức năng trong nhà vẫn chạy | App + ESP32 | Mới |
| MK02 | ESP32 mất kết nối: app báo offline, khóa nút, an toàn tại chỗ vẫn chạy | App + ESP32 | Mới |
| MK03 | Lệnh không có phản hồi sau 3 s → báo lỗi | App | Mới |

Tiền tố mã: TB thiết bị · CD trạm cửa · QL quản lý · DK điều khiển · GN giọng nói · CB cảnh báo · LS lịch sử · AT từ xa & an toàn · MK mất kết nối.

## 4. Chức năng chi tiết theo phân hệ

Mỗi phân hệ dưới đây mô tả người dùng thấy gì và hệ thống làm gì theo từng bước.

### 4.1. Thiết bị – ESP32 (TB01–TB12)

V3.0 giữ các chức năng tại chỗ của V2.5, chuyển giao tiếp mạng sang MQTT và cập nhật xử lý xác thực, sự kiện theo kế hoạch firmware.

- **Nhận lệnh:** nhận tin trên topic `.../set` → gọi đúng hàm sẵn có (`datDenPhongKhach()`, `datQuatHut()`, `moCua()`) → gửi lại trạng thái thật lên `.../state`.
- **Lệnh mở cửa:** ESP32 kiểm tra giờ NTP, từ chối nếu thời điểm lệnh lệch quá 10 giây hoặc cửa đang khóa tạm. Nút mở cửa trên app C# yêu cầu mật khẩu tài khoản. V0 trên Blynk gửi yêu cầu qua bộ điều phối theo mục 4.8. Cửa tự đóng sau 5 giây.
- **Sự kiện tại cửa:** ESP32 báo trạng thái vật lý qua `home/cua/state` và kết quả lệnh MQTT qua `home/cua/ketqua`. Khi xác thực sai tới ngưỡng khóa tạm, ESP32 gửi cảnh báo `DOT_NHAP` qua `home/canhbao` nếu broker đang kết nối.
- **Cảm biến:** gửi nhiệt độ, độ ẩm, gas, trạng thái gas mỗi 5 s.
- **Online/offline:** khi kết nối gửi `online`; khi mất điện hay mất Wi-Fi, broker tự báo `offline` thay ESP32 (Last Will). Tự kết nối lại mà không làm treo các chức năng khác.
- **Không đổi:** gas → còi + quạt hút, vân tay/PIN, menu Admin, PIR, nút chạm, 2 LCD, khởi động tắt hết relay.

### 4.2. Trạm cửa – nhận diện khuôn mặt (CD01–CD04)

1. Webcam chạy liên tục; app vẽ khung quanh mặt lớn nhất, bỏ qua mặt nhỏ hơn 80 px.
2. Mặt được biến thành dãy số (embedding) và so với những người đã đăng ký; màn hình hiện tên + độ giống.
3. **Người quen:** 3 khung hình liên tiếp cùng ra một người, đủ ngưỡng, có quyền mở cửa → gửi lệnh mở qua bộ điều phối → khung xanh "Chào Trường – Đã mở cửa". Sau đó nghỉ 10 s (cooldown).
4. **Người quen nhưng không có quyền:** khung vàng "Không có quyền", ghi lịch sử, không mở.
5. **Người lạ:** khung đỏ; không nhận ra liên tục quá 5 s → tạo cảnh báo "Người lạ trước cửa", ghi lịch sử (không lưu ảnh người lạ).
6. **Nếu kịp – chống ảnh giả:** yêu cầu chớp mắt trước khi mở; ảnh in hay ảnh trên điện thoại không chớp mắt nên bị từ chối.

### 4.3. Quản lý người dùng và khuôn mặt (QL01–QL05)

- **Đăng nhập:** tên + mật khẩu (lưu dạng băm); app mở đúng các màn hình theo vai trò.
- **Quản lý tài khoản (Admin):** thêm, sửa, khóa tài khoản; gán vai trò Admin / Thành viên / Khách.
- **Đăng ký khuôn mặt (Admin):** chọn người → đứng trước webcam → app tự chụp 1–3 ảnh, tối thiểu 1 (nhìn thẳng, nghiêng trái, nghiêng phải) → lưu dãy số → tick "Được mở cửa". Ảnh lưu ở `data/faces/<tên đăng nhập>/01.jpg…03.jpg`, embedding lưu trong bảng `khuon_mat`. Thư mục gốc `data/` đổi được trong Cài đặt. Tên đăng nhập không đổi được sau khi tạo vì là tên thư mục ảnh.
- **Xóa / đăng ký lại:** khi đổi kiểu tóc, đeo kính, hoặc người không còn ở nhà.
- **Cài đặt:** ngưỡng nhận diện, thời gian cooldown, thời gian chờ lệnh mở cửa. Khi bấm nút mở cửa, app hỏi lại mật khẩu tài khoản. Khi Admin đổi PIN cửa dùng trên keypad, app gửi yêu cầu riêng qua MQTT và yêu cầu PIN cửa hiện tại hoặc Master PIN. App đọc cấu hình broker từ `appsettings.json` và lưu token Blynk trong `settings.json`. ESP32 đọc Wi-Fi và địa chỉ broker từ `secrets.h`. Cấu hình mạng ESP32 qua USB là phần dự kiến. [Cấu hình hiện tại](README.md#cấu-hình-wi-fi-và-mqtt) · [Kế hoạch USB](docs/firmware-v3-plan.md#9-cấu-hình-mạng-v30-và-demo)

### 4.4. Điều khiển và giám sát (DK01–DK03)

- Mỗi thiết bị là một ô: tên, trạng thái thật (BẬT/TẮT), nút bấm. Bấm xong, ô hiện "Đang gửi…" cho đến khi ESP32 báo lại.
- Góc trên hiện ESP32 đang online hay offline; offline thì mọi nút bị khóa.
- Ô cảm biến: nhiệt độ, độ ẩm, gas, trạng thái gas (An toàn / Cảnh báo / Thông gió) + biểu đồ 24 giờ.
- Nút "Mở cửa" yêu cầu xác thực lại bằng mật khẩu tài khoản trước khi gửi lệnh.

### 4.5. Trợ lý giọng nói (GN01, GN02, GN04)

1. Người dùng bấm mic hoặc phím cách rồi nói, ví dụ "bật đèn phòng khách". Bấm lại để gửi ngay hoặc chờ app tự dừng khi im lặng.
2. Zipformer-vi int8 qua Sherpa-ONNX chuyển giọng nói tiếng Việt thành chữ, chạy offline trên laptop.
3. App tách hành động (bật/tắt), thiết bị (đèn/quạt), phòng (khách/ngủ/hành lang) bằng từ khóa.
4. Lệnh đi qua bộ điều phối như mọi lệnh khác. **Giọng nói không được mở cửa** (ai nói cũng được nên không an toàn); app trả lời "Hãy mở cửa bằng khuôn mặt hoặc vân tay".
5. App hiện câu nghe được và kết quả. Khi ESP32 xác nhận, app hiển thị trạng thái đã thực hiện. Giọng Hoài My phát từ file WAV đóng gói và dùng câu “Đã gửi lệnh” khi báo đã gửi lệnh điều khiển.

Các câu lệnh hỗ trợ: bật/tắt đèn phòng khách, phòng ngủ, hành lang; bật/tắt quạt; bật/tắt tất cả đèn; hỏi nhiệt độ, độ ẩm, gas.

### 4.6. Cảnh báo (CB01–CB02)

| Loại | Khi nào | Phản ứng tại chỗ (ESP32) | Trên app |
| --- | --- | --- | --- |
| Gas | Gas ≥ 1800 hai lần đọc liên tiếp | Còi + quạt hút | Popup đỏ + âm báo |
| Đột nhập | Sai vân tay/PIN 3 lần | Khóa tạm 10 s + còi | Popup đỏ |
| Người lạ | Không nhận ra quá 5 s | — | Popup kèm ảnh chụp |
| Thiết bị offline | Broker báo ESP32 mất kết nối | Vẫn chạy an toàn tại chỗ | Popup vàng, khóa nút |

Mọi cảnh báo được lưu vào danh sách, người dùng đánh dấu "Đã xem".

### 4.7. Lịch sử và dữ liệu (LS01–LS03)

- **Lịch sử ra vào:** thời gian, người, cách mở (khuôn mặt / vân tay / PIN / từ app), kết quả, ảnh (nếu có). Lọc theo ngày và theo người.
- **Nhật ký lệnh:** mọi lệnh từ mọi nguồn, kể cả lệnh bị chặn và lý do ("Khách không được mở cửa", "Lệnh quá hạn"). Đây cũng là nguồn số liệu thời gian đáp ứng cho thực nghiệm.
- **Dữ liệu cảm biến:** lưu mỗi 1 phút để vẽ biểu đồ.

### 4.8. Điều khiển từ xa và lớp an toàn (AT01–AT06)

Bộ điều phối kiểm tra mỗi lệnh theo thứ tự; trượt bước nào thì chặn và ghi lý do vào nhật ký.

1. **Quyền:** với lệnh từ app C#, kiểm tra quyền theo vai trò. Với lệnh từ dashboard, quyền truy cập do Blynk quản lý.
2. **Xác nhận:** nút mở cửa trên app C# yêu cầu mật khẩu tài khoản. V0 trên Blynk gửi yêu cầu qua bộ điều phối mà không có bước xác thực lại bằng mật khẩu tài khoản.
3. **Khóa liên động:** đang cảnh báo gas thì không cho tắt quạt hút; đang khóa tạm thì không cho mở cửa.
4. **Tần suất:** tối đa 1 lệnh/giây cho mỗi thiết bị, chống bấm liên tục làm relay đóng cắt dồn dập.
5. **Hạn dùng:** lệnh mang `ts` là thời điểm gửi tính bằng giây Unix. ESP32 dùng giờ NTP và trả `TRE` khi `ts` lệch quá 10 giây so với giờ trên mạch.

Để điều khiển từ xa, mở dashboard Blynk trên điện thoại hoặc trình duyệt. App C# trên laptop nhận lệnh, chuyển qua bộ điều phối rồi gửi MQTT tới ESP32. App phản chiếu trạng thái thiết bị từ MQTT lên Blynk. V0 vẫn chịu kiểm tra hạn lệnh và khóa tạm.

### 4.9. Xử lý mất kết nối (MK01–MK03)

| Tình huống | Hệ thống làm gì |
| --- | --- |
| Mất Internet | Trong nhà chạy bình thường qua Mosquitto: nhận diện mở cửa, giọng nói (từ khóa), nút bấm. Điều khiển qua Blynk tạm ngừng. |
| Laptop tắt hoặc app treo | Mất điều khiển qua app và Blynk. ESP32 vẫn chạy: vân tay/PIN mở cửa, gas → còi + quạt, nút chạm, PIR, LCD. |
| ESP32 mất điện hoặc Wi-Fi | App báo offline khi broker phát Last Will và khóa nút. Khi ESP32 khởi động lại, servo về vị trí đóng. |
| Có mạng lại | ESP32 tự kết nối, gửi lại trạng thái; app đọc trạng thái mới nhất và mở khóa nút. |
| Lệnh gửi đi nhưng không có phản hồi sau 3 s | App báo "Thiết bị không phản hồi", giữ trạng thái cũ, ghi nhật ký lỗi. |

## 5. Các màn hình của app C#

Danh sách màn hình theo bản thiết kế giao diện "SmartHome S0 – Thiết kế hệ thống". Menu bên trái chỉ hiện màn hình mà vai trò được phép dùng.

| # | Màn hình | Thành phần chính | Ai thấy | Chức năng |
| --- | --- | --- | --- | --- |
| 1 | Đăng nhập | Ô tên, mật khẩu, nút Đăng nhập | Tất cả | QL01 |
| 2 | Tổng quan | Trạng thái ESP32 online/offline, nhiệt độ/độ ẩm/gas, cảnh báo mới, lượt ra vào gần nhất | Tất cả | DK01, DK03, CB01 |
| 3 | Thiết bị | Ô đèn PK, đèn PN, đèn HL, quạt hút với trạng thái thật và nút bấm; biểu đồ cảm biến | Tất cả (Khách chỉ đèn PK) | DK01–DK03 |
| 4 | Cửa | Trạng thái cửa, nút Mở cửa xác thực bằng mật khẩu tài khoản, lịch sử mở cửa gần nhất | Admin, Thành viên | DK02, AT03 |
| 5 | Camera | Khung camera, khung mặt + tên + độ giống, dòng trạng thái (Đã mở / Không có quyền / Người lạ) | Admin, Thành viên (chỉ trên laptop tại nhà) | CD01–CD04 |
| 6 | Thành viên | Danh sách người, vai trò, quyền mở cửa; Thêm, Sửa (khóa ô tên đăng nhập), Khóa, Đăng ký khuôn mặt (chụp 1–3 ảnh) | Admin | QL02–QL04 |
| 7 | Giọng nói | Nút mic giữ để nói, khung hội thoại, gợi ý câu lệnh | Admin, Thành viên | GN01, GN02, GN04 |
| 8 | Lịch sử | Ra vào, Nhật ký lệnh, Cảnh báo, Cảm biến; lọc theo ngày, người | Admin (tất cả), Thành viên (của mình) | LS01–LS03, CB02 |
| 9 | Kết nối | Trạng thái MQTT, ESP32 và Blynk; địa chỉ broker và token Blynk. Cấu hình Wi-Fi ESP32 qua USB là phần dự kiến | Admin | QL05 |
| 10 | Cài đặt | Ngưỡng nhận diện, cooldown, thời gian chờ lệnh, PIN mở cửa chung, thư mục dữ liệu | Admin | QL05 |
| 11 | Kiosk | Màn hình toàn khung đặt ở cửa: camera và lời chào, không cần đăng nhập | Chạy trên laptop tại nhà | CD01–CD03 |

Popup cảnh báo (CB01) hiện đè lên màn hình đang mở, bất kể đang ở màn hình nào.

## 6. Giao tiếp MQTT

App gửi lệnh vào `.../set`. ESP32 phát trạng thái vật lý qua `.../state` và kết quả mở cửa hoặc đổi PIN qua `.../ketqua`. Broker giữ bản tin retained mới nhất để bên vừa kết nối có thể đọc lại trạng thái.

| Topic | Chiều | Nội dung | Giữ | Thay cho Blynk |
| --- | --- | --- | --- | --- |
| `home/esp32/status` | ESP32 → app | `online` / `offline` (Last Will) | Có | — |
| `home/den/phongkhach/set` | App → ESP32 | `ON` / `OFF` | Không | V4 |
| `home/den/phongkhach/state` | ESP32 → app | `ON` / `OFF` | Có | V4 |
| `home/den/phongngu/set`, `/state` | Như trên | `ON` / `OFF` | state: có | V6 |
| `home/den/hanhlang/set`, `/state` | Như trên | `ON` / `OFF` | state: có | V5 |
| `home/quat/set`, `/state` | Như trên | `ON` / `OFF` | state: có | V7 |
| `home/cua/set` | App → ESP32 | `{"cmd":"OPEN","by":"<tên đăng nhập>","ts":...}`. Xác thực mật khẩu tài khoản diễn ra trong app | Không | V0 |
| `home/cua/state` | ESP32 → app | `MO` / `DONG` | Có | V8 |
| `home/cua/ketqua` | ESP32 → app | `{"by":...,"kq":...}`, ví dụ `OK`, `TRE`, `KHOA_TAM`, `CHUA_CO_GIO` | Không | — |
| `home/cua/pin/set` | App → ESP32 | Yêu cầu đổi PIN với `loai`, `old`, `new`, `by` và `ts` | Không | — |
| `home/cua/pin/ketqua` | ESP32 → app | Kết quả đổi PIN với `by`, `loai` và `kq` | Không | — |
| `home/cua/pin/sukien` | ESP32 phát | PIN đã đổi tại keypad, gồm `loai` và `nguon` | Không | — |
| `home/moitruong` | ESP32 → app | `{"t":28.5,"h":70,"gas":900,"gas_state":"AN_TOAN"}` mỗi 5 s | Có | V1, V2, V3 |
| `home/canhbao` | ESP32 → app | `{"type":"GAS"}` hoặc `{"type":"DOT_NHAP"}` kèm `ts` | Không | event `bao_dong` |

App gửi lệnh MQTT với QoS 1 và không retained. ESP32 phát bản tin bằng PubSubClient với QoS 0. App lấy cảnh báo đột nhập từ `home/canhbao` và theo dõi chuyển trạng thái gas từ `home/moitruong`. MQTT chạy trong mạng nội bộ, còn app C# kết nối Blynk qua HTTPS.

## 7. Cơ sở dữ liệu SQLite

SQLite lưu bảy bảng trong một file trên laptop tại nhà. Dashboard Blynk nhận trạng thái do app C# phản chiếu.

| Bảng | Cột chính | Dùng cho |
| --- | --- | --- |
| `nguoi_dung` | id, ten\_dang\_nhap, mat\_khau\_bam, ho\_ten, vai\_tro (ADMIN/THANH\_VIEN/KHACH), duoc\_mo\_cua, dang\_hoat\_dong | QL01–QL02 |
| `khuon_mat` | id, nguoi\_dung\_id, embedding (BLOB), anh\_mau, ngay\_tao | QL03–QL04, CD02 |
| `log_ra_vao` | id, thoi\_gian, nguoi\_dung\_id (rỗng nếu người lạ), cach\_mo (FACE/FINGERPRINT/PIN/APP), ket\_qua (MO/TU\_CHOI), do\_giong, anh | LS01, CD02–CD03 |
| `nhat_ky_lenh` | id, thoi\_gian\_gui, thoi\_gian\_phan\_hoi, nguoi\_dung\_id, nguon (FACE/VOICE/BUTTON/REMOTE), thiet\_bi, lenh, ket\_qua (OK/CHAN/LOI), ly\_do | LS02, AT02, số liệu thời gian đáp ứng |
| `canh_bao` | id, thoi\_gian, loai (GAS/DOT\_NHAP/NGUOI\_LA/OFFLINE), noi\_dung, anh, da\_xem | CB01–CB02 |
| `cam_bien` | thoi\_gian, nhiet\_do, do\_am, gas, trang\_thai\_gas | LS03, DK03 |
| `cai_dat` | khoa, gia\_tri | QL05 |

Cột `thoi_gian_gui` và `thoi_gian_phan_hoi` trong `nhat_ky_lenh` cho ra thẳng thời gian đáp ứng từng lệnh, không cần bấm đồng hồ khi thực nghiệm.

## 8. Đối chiếu với nhiệm vụ đề tài và thực nghiệm

Cả 5 nhiệm vụ đều có chức năng đáp ứng; mỗi kịch bản thực nghiệm kiểm tra một nhóm chức năng cụ thể.

| Nhiệm vụ đề tài | Chức năng đáp ứng |
| --- | --- |
| NV1 – Kiến trúc: khuôn mặt, giọng nói, cảm biến, tải điện | Mục 1 + TB01–TB12 |
| NV2 – AI nhận diện, giọng nói, phối hợp bộ điều khiển, giao diện | CD01–CD04, GN01, GN02, GN04, AT02, DK01–DK03 |
| NV3 – Mô hình, độ chính xác, thời gian đáp ứng, người không hợp lệ, mất kết nối | CD03–CD04, TB04, MK01–MK03, `nhat_ky_lenh` |
| NV4 – Từ xa qua Internet, lưu dữ liệu, cảnh báo, phân quyền, an toàn lệnh từ xa | AT01–AT06, LS01–LS03, CB01–CB02, QL01–QL02 |
| NV5 – Thực nghiệm, bàn giao | Bảng kịch bản dưới đây + tài liệu này |

| # | Kịch bản | Chức năng được kiểm tra | Số liệu ghi lại |
| --- | --- | --- | --- |
| 1 | Chủ nhà về, đứng trước camera | CD01–CD02, TB02, LS01 | Tỷ lệ nhận đúng, FRR, thời gian mặt → cửa mở |
| 2 | Người lạ đứng trước cửa | CD03, CB01 | FAR, thời gian ra cảnh báo |
| 3 | Đưa ảnh in / ảnh điện thoại trước camera | CD04 (hoặc ghi nhận hạn chế nếu chưa làm) | Số lần bị lừa / số lần thử |
| 4 | Ra lệnh giọng nói, có và không có tiếng ồn | GN01, GN02, GN04 | Độ chính xác lệnh, thời gian nói → relay |
| 5 | Điều khiển bằng Blynk trên điện thoại qua 4G, gồm bật/tắt tải và nút V0 | AT01, DK02, TB02 | Thời gian từ lúc bấm đến khi relay hoặc servo phản hồi |
| 6 | Tài khoản Khách trên app C# cố mở cửa hoặc ra lệnh mở cửa bằng giọng nói | AT02–AT03, GN02 | Lệnh bị chặn + lý do trong nhật ký |
| 7 | Mô phỏng gas khi đã rút Internet | TB07, AT05, CB01 | Thời gian còi + quạt bật; không tắt được quạt |
| 8 | Rút Internet | MK01 | Chức năng nào vẫn chạy |
| 9 | Rút điện / Wi-Fi ESP32, rồi cắm lại | TB11, MK02, CB01 | Thời gian phát hiện offline, thời gian kết nối lại |
| 10 | Lệnh mở cửa có `ts` cũ hơn giờ ESP32 quá 10 giây | AT04 | `home/cua/ketqua` trả `TRE`, cửa không mở |
