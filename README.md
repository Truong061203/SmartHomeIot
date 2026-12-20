# Dự án ESP32 Smart Home IoT

Đây là dự án nhà thông minh dùng ESP32. Bản chính để nạp code là:

`firmware/SmartHome_ESP32/SmartHome_ESP32.ino`

> **Firmware hiện tại là V3.0-S6c.** ESP32 dùng MQTT qua Mosquitto để điều khiển đèn, quạt, cửa, đổi PIN và gửi trạng thái, số đo môi trường, cảnh báo. Ứng dụng C# kết nối Blynk để điều khiển và theo dõi từ xa. Sketch đã biên dịch thành công ngày 18/12/2026. [Hướng dẫn nạp firmware](firmware/README.md)
>
> **Cách thử kết nối MQTT**
> 1. Arduino IDE: cài thư viện **PubSubClient** (Nick O'Leary).
> 2. Laptop: cài Mosquitto, thêm `listener 1883` và `allow_anonymous true` vào `mosquitto.conf` (chỉ để thử trong mạng nhà), mở cổng 1883 ở Windows Firewall, chạy `ipconfig` lấy IP LAN.
> 3. `secrets.h`: điền SSID/mật khẩu Wi-Fi 2,4 GHz và thêm `#define MQTT_BROKER_IP "<IP laptop>"`. Để trống thì chạy offline.
> 4. Nạp sketch và mở Serial Monitor ở `115200`. Kiểm tra log `[MQTT] Da ket noi` và giá trị `online` tại `home/esp32/status`.
> 5. MQTT Explorer nối tới IP laptop, cổng 1883. Publish `ON`/`OFF` vào `home/den/phongkhach|phongngu|hanhlang/set` và `home/quat/set`; đối chiếu relay với `.../state`.
> 6. Xem `home/moitruong` (JSON mỗi 5 s). Ngắt Wi-Fi ESP32 thì `home/esp32/status` thành `offline`.
> 7. Cửa (S6c): chờ Serial báo đã có giờ NTP, publish `{"cmd":"OPEN","by":"test","ts":<epoch giây hiện tại>}` vào `home/cua/set`. Cửa mở, `home/cua/state` thành `MO` rồi `DONG`, `home/cua/ketqua` báo kết quả. Gửi lại với `ts` cũ hơn 10 s thì bị bỏ (`TRE`).
>
> Khi mất Wi-Fi hoặc broker, cửa, gas, vân tay, PIN vẫn chạy tại chỗ; ESP32 tự nối lại (Wi-Fi 30 s, broker 10 s). Mỗi lần thử nối broker có thể chặn tối đa khoảng 2 s.

## Kiến trúc V3.0

```text
Điện thoại/web ◄──► Blynk Cloud ◄── HTTPS ──► App C# tại nhà ◄──► Mosquitto ◄──► ESP32
```

- ESP32 bỏ Blynk SDK, chỉ nói MQTT với Mosquitto trên laptop.
- App C# nhận lệnh từ khuôn mặt, giọng nói, nút trên app và Blynk. Bộ điều phối áp dụng quyền và quy tắc an toàn theo nguồn lệnh trước khi gửi xuống ESP32.
- Dashboard Blynk gửi yêu cầu điều khiển qua app C# và hiển thị trạng thái ESP32 do app phản chiếu từ Mosquitto.
- Nút mở cửa trên app C# hỏi lại mật khẩu tài khoản của người bấm; PIN chung chỉ dùng ở keypad. Nút V0 trên Blynk được miễn PIN và vẫn chịu kiểm tra hạn lệnh, khóa tạm.
- [Kế hoạch firmware V3.0](docs/firmware-v3-plan.md) mô tả các mốc triển khai. [Mục cấu hình mạng V3.0](docs/firmware-v3-plan.md#9-cấu-hình-mạng-v30-và-demo) mô tả cách quét và đổi Wi-Fi, IP broker qua USB trong màn Kết nối của app C#.

## Chức năng chính (V3.0-S6c)

- Mở cửa bằng keypad, vân tay hoặc lệnh MQTT `home/cua/set` (có kiểm tra giờ NTP, hạn lệnh 10 s, khóa tạm).
- Tự đóng cửa bằng servo sau 5 giây.
- Khóa tạm 10 giây nếu nhập sai PIN/vân tay quá 3 lần.
- Bỏ qua đọc gas 30 giây đầu khi khởi động để tránh MQ2 làm quạt bật giả.
- Admin Menu trên keypad để thêm/xóa vân tay và đổi PIN mở cửa.
- Đọc nhiệt độ/độ ẩm bằng DHT11.
- Đọc khí gas bằng MQ2, bật còi và quạt hút khi vượt ngưỡng.
- Điều khiển đèn phòng khách, hành lang, phòng ngủ bằng relay.
- Bật đèn hành lang theo PIR.
- Bật/tắt đèn phòng khách và phòng ngủ bằng cảm ứng touch.
- Hiển thị trạng thái trên 2 LCD I2C.
- Điều khiển đèn/quạt và gửi dữ liệu môi trường qua MQTT. App C# phản chiếu trạng thái lên dashboard Blynk khi đã cấu hình kết nối.

## Cấu trúc thư mục dự án

```text
SmartHomeIot/
├── README.md                       # Tổng quan và hướng dẫn vận hành
├── PROJECT_CONTEXT.md              # Đề bài và hướng phát triển
├── CLAUDE.md                       # Quyết định đã chốt + luật làm việc (cho AI)
├── Đặc tả chức năng...md           # Đặc tả chức năng của đồ án tốt nghiệp
├── .gitignore
├── app/
│   ├── SmartHome.sln
│   ├── SmartHome/                  # Ứng dụng C# WPF
│   └── SmartHome.Tests/            # Bộ test .NET
├── firmware/
│   ├── README.md
│   └── SmartHome_ESP32/
│       └── SmartHome_ESP32.ino      # Chương trình nạp ESP32
└── docs/
    ├── firmware-v3-plan.md         # Kế hoạch firmware V3.0 (MQTT) đã duyệt
    ├── blynk-dashboard.md          # Thiết lập điều khiển từ xa
    ├── huong-dan-giong-noi.md       # Cài đặt và kiểm tra Zipformer
    ├── archive/                    # Ghi chú kỹ thuật lịch sử
    └── course-project/             # Tài liệu đồ án cơ sở ngành
        └── report.docx
```

### Tài liệu dự án

- [Đề bài và hướng phát triển](PROJECT_CONTEXT.md)
- [Đặc tả chức năng V3.0](%C4%90%E1%BA%B7c%20t%E1%BA%A3%20ch%E1%BB%A9c%20n%C4%83ng%20%E2%80%93%20Nh%C3%A0%20th%C3%B4ng%20minh%20%28App%20desktop%20C%23%20%2B%20ESP32%29.md)
- [Kế hoạch firmware V3.0](docs/firmware-v3-plan.md)
- [Báo cáo đồ án cơ sở ngành](docs/course-project/report.docx)
- [Cài đặt và kiểm tra giọng nói offline](docs/huong-dan-giong-noi.md)
- [Thiết lập dashboard Blynk](docs/blynk-dashboard.md)

## Cấu hình Wi-Fi và MQTT

Trong `firmware/SmartHome_ESP32/`, sao chép `secrets.example.h` thành `secrets.h` và điền:

```cpp
#define MQTT_BROKER_IP "192.168.x.x"   // IP laptop chạy Mosquitto
char ssid[] = "TEN_WIFI_2_4GHZ";
char pass[] = "MAT_KHAU_WIFI";
```

Git bỏ qua `secrets.h`. Để trống `ssid` hoặc `MQTT_BROKER_IP` thì sketch chạy ngoại tuyến. Giá trị này chỉ là mặc định: sau khi nạp bản có `UsbCauHinh.ino`, đổi Wi-Fi và IP broker bằng cáp USB trong màn Kết nối của app (ESP32 lưu vào `Preferences` và ưu tiên giá trị đã lưu). Cấu hình qua USB chưa thử trên mạch. Dòng `BLYNK_AUTH_TOKEN` cũ (nếu còn) không được dùng nữa.

## Chân kết nối phần cứng

| Thiết bị | Chân ESP32 |
| --- | --- |
| DHT11 | GPIO 4 |
| MQ2 | GPIO 35 |
| PIR | GPIO 34 |
| Touch phòng khách | GPIO 36 |
| Touch phòng ngủ | GPIO 39 |
| Relay quạt hút | GPIO 5 |
| Relay đèn phòng khách | GPIO 18 |
| Relay đèn hành lang | GPIO 19 |
| Relay đèn phòng ngủ | GPIO 23 |
| Servo cửa | GPIO 2 |
| Buzzer | GPIO 15 |
| I2C SDA | GPIO 21 |
| I2C SCL | GPIO 22 |
| AS608 RX/TX | GPIO 16/17 |

Mỗi relay có cấu hình cực kích riêng (các module trên mạch không cùng loại):

```cpp
const bool RELAY_FAN_ACTIVE_LOW = false;  // true = LOW là BẬT, false = HIGH là BẬT
const bool RELAY_PK_ACTIVE_LOW  = true;
const bool RELAY_HL_ACTIVE_LOW  = false;
const bool RELAY_PN_ACTIVE_LOW  = true;
```

Relay nào bật/tắt ngược thì đổi đúng hằng của relay đó. Để dò cực, đặt `TU_KIEM_TRA_RELAY = true`: lúc khởi động ESP32 lần lượt đặt từng relay ở LOW rồi HIGH (mỗi mức 3 giây) và in log `[TEST]`. Mức nào làm thiết bị BẬT thì module kích mức đó. Dò xong đặt `false`. Log debug `[IO]`, `[RELAY]`, `*_RAW` bật/tắt bằng `DEBUG_IO`.

Khi khởi động, code ép tất cả relay về OFF. Riêng MQ2 được bỏ qua 30 giây đầu vì cảm biến gas thường cần ổn định sau khi cấp nguồn; nếu không bỏ qua, giá trị gas có thể cao giả và làm quạt hút bật ngay. Sau thời gian này, gas phải vượt ngưỡng 2 lần đọc liên tiếp thì quạt mới tự bật theo cảnh báo.

## Topic MQTT (S6b/S6c)

| Topic | Hướng | Nội dung |
| --- | --- | --- |
| `home/den/phongkhach/set`, `phongngu/set`, `hanhlang/set` | vào ESP32 | `ON` / `OFF` |
| `home/quat/set` | vào ESP32 | `ON` / `OFF` (gas đang cảnh báo thì quạt ưu tiên gas) |
| `home/den/.../state`, `home/quat/state` | ra | `ON` / `OFF`, retained |
| `home/moitruong` | ra, mỗi 5 s | `{"t":..,"h":..,"gas":..,"gas_state":"AN_TOAN"}` |
| `home/esp32/status` | ra | `online` / `offline` (Last Will), retained |
| `home/cua/set` | vào ESP32 | `{"cmd":"OPEN","by":"...","ts":<epoch giây>}` |
| `home/cua/state` | ra | `MO` / `DONG`, retained |
| `home/cua/ketqua` | ra | `{"by":..,"kq":..}`, ví dụ `TRE`, `KHOA_TAM`, `CHUA_CO_GIO` khi bị từ chối |
| `home/cua/pin/set` | vào ESP32 | đổi PIN, chi tiết ở [kế hoạch firmware](docs/firmware-v3-plan.md#lát-3--s6c-cửa-qua-mqtt-và-kiểm-tra-an-toàn) |
| `home/cua/pin/ketqua`, `home/cua/pin/sukien` | ra | kết quả đổi PIN; báo PIN vừa đổi tại keypad (không kèm PIN) |
| `home/canhbao` | ra | Cảnh báo gas hoặc xác thực sai nhiều lần, JSON gồm `type` (`GAS` hoặc `DOT_NHAP`) và `ts`. Gửi QoS 0, không retained |

Firmware ghi cảnh báo trên Serial và gửi MQTT nếu broker đang kết nối.

## Cách test nhanh

Sau khi lắp lại PCB hoặc đổi dây, đối chiếu [bảng chân kết nối](#chân-kết-nối-phần-cứng). Nạp `firmware/SmartHome_ESP32/SmartHome_ESP32.ino` và mở Serial Monitor ở `115200`. Dùng PIN đang lưu trên ESP32, Master PIN của bản nạp và vân tay đã đăng ký. Với các bước MQTT, chuẩn bị Wi‑Fi 2,4 GHz và [cấu hình Wi-Fi và MQTT](#cấu-hình-wi-fi-và-mqtt).

Để thử riêng phần tại chỗ (log khởi động, keypad, mở cửa), để trống SSID trong `secrets.h` thì ESP32 bỏ qua Wi‑Fi và chạy offline ngay. Nếu có SSID, lúc khởi động ESP32 chờ Wi‑Fi tối đa khoảng 12 giây rồi thử nối broker một lần, sau đó chạy tiếp và tự nối lại nền.

| Mục | Thao tác | Kết quả mong đợi |
| --- | --- | --- |
| Khởi động | Bật nguồn hoặc reset ESP32. Quan sát relay, servo, LCD, còi và Serial. | Khi khởi tạo, cả bốn relay tắt, servo về vị trí đóng và hai LCD hiển thị. Serial hiện `Da nap PIN mo cua`. Còi bíp một lần khi khởi tạo xong. LCD cửa hiện `Van tay: OK` nếu AS608 kết nối được. |
| Mở cửa tại chỗ | Nhập PIN đúng rồi bấm `#`. Sau khi cửa đóng, thử lại bằng vân tay đã đăng ký và nhấc ngón tay ra. | Mỗi lần xác thực đúng, servo mở rồi tự đóng sau khoảng 5 giây. Nếu có MQTT, `home/cua/state` đổi theo. |
| Khóa tạm | Ngay sau một lần mở hợp lệ và cửa đã đóng, nhập PIN sai rồi bấm `#` ba lần. Trong lúc LCD báo khóa, thử lại bằng PIN đúng và vân tay đã đăng ký. | Lần sai thứ ba kích hoạt còi và khóa tạm khoảng 10 giây. Cửa giữ nguyên khi thử trong thời gian khóa. Khi hết khóa, PIN đúng mở được cửa. Serial ghi dòng `CANH_BAO`. |
| Menu Admin | Bấm `A`, nhập Master PIN rồi bấm `#`. Bấm `4` để xem số vân tay đã lưu, rồi bấm `D`. | LCD hiện menu Admin, đếm được vân tay nếu AS608 đã kết nối và trở lại màn hình chờ khi thoát. |
| Đèn tại chỗ | Tắt đèn hành lang bằng MQTT (`home/den/hanhlang/set` = `OFF`) nếu đèn đang bật tay, rồi đi qua PIR. Chạm lần lượt nút phòng khách và phòng ngủ. | PIR bật đèn hành lang. Nếu PIR không phát hiện thêm cạnh lên, đèn tự tắt sau khoảng 10 giây. Mỗi nút chạm đảo trạng thái của đèn tương ứng. |
| Cảm biến và MQTT | Quan sát nhiệt độ, độ ẩm, gas trên LCD và Serial. Khi đã nối broker, xem `home/moitruong`, gửi `ON`/`OFF` vào ba topic đèn và `home/quat/set`. Thử quạt sau 30 giây đầu khi gas đang ở trạng thái an toàn. | `home/moitruong` cập nhật khoảng 5 giây. Relay phản hồi theo lệnh và `.../state` khớp trạng thái relay. |
| Gas khi có mạng | Sau 30 giây đầu, dùng tín hiệu mô phỏng MQ-2 trên bàn thử. Giữ giá trị ADC từ `1800` trở lên trong ít nhất hai lần đọc liên tiếp. Gửi `OFF` vào `home/quat/set`, sau đó đưa ADC về `1500` hoặc thấp hơn. | LCD/Serial báo `CANH BAO`, còi và quạt bật, `home/moitruong` có `gas_state` = `CANH_BAO`. Lệnh `OFF` chưa tắt quạt trong lúc cảnh báo hoặc thông gió. Khi chuyển sang `THONG GIO`, còi gas tắt và quạt chạy thêm khoảng 30 giây nếu tín hiệu không vượt lại ngưỡng. Sau đó quạt làm theo lệnh MQTT gần nhất. |
| Mất Wi‑Fi | Tắt Wi‑Fi mà ESP32 đã được cấu hình để kết nối, rồi khởi động lại mạch. Sau khi khởi tạo xong, thử mở bằng PIN và vân tay, thử nút chạm, PIR và lặp kịch bản mô phỏng gas sau 30 giây đầu. | Khi kết nối thất bại, LCD cửa thoáng hiện `WIFI:LOI` và `Chay offline`. Keypad, vân tay, tự đóng cửa, PIR, nút chạm, LCD và cảnh báo gas tại chỗ vẫn hoạt động. Lệnh MQTT cần kết nối; khi có lại Wi‑Fi và broker, ESP32 tự nối lại và đồng bộ `state`. |

Nếu Wi‑Fi kết nối được, Serial hiện `Da ket noi IP` và LCD cửa thoáng hiện `WIFI:OK`. Sau đó `MQTT:OK` cho biết đã nối broker, còn `MQTT:LOI` cho biết chưa nối được và ESP32 sẽ thử lại sau.

Khi thử trên mạch, ghi **Đạt**, **Không đạt** hoặc **Chưa thử** cho từng dòng. Nếu cần chia sẻ log để chẩn đoán, xóa các dòng có PIN hoặc phím vừa nhập trước khi gửi.

## Hiển thị LCD môi trường

LCD môi trường được viết ngắn để LCD 16x2 vẫn nhìn được đủ thông tin chính:

```text
T:25.0C DA:60%
G:1234 ANTOAN
```

Ý nghĩa:

- `T`: nhiệt độ.
- `DA`: độ ẩm.
- `G`: giá trị khí gas MQ2.
- `ANTOAN`, `CANHBAO`, `THONGGIO`: trạng thái khí gas.

Nếu dùng LCD 20x4, dòng 3 và dòng 4 vẫn hiển thị thêm gas và trạng thái chi tiết hơn.

## Hiển thị LCD cửa

LCD cửa cũng được viết ngắn để LCD 16x2 vẫn nhìn được trạng thái chính.

Màn hình chờ:

```text
CUA:KHOA PIN/VT
PIN:     A:ADMIN
```

Khi nhập PIN:

```text
CUA:KHOA PIN/VT
PIN:***      #OK
```

Ý nghĩa:

- `CUA:KHOA`: cửa đang đóng/khóa.
- `PIN/VT`: có thể mở bằng PIN hoặc vân tay.
- `A:ADMIN`: bấm `A` để vào quản trị.
- `#OK`: bấm `#` để xác nhận PIN.
- `*`: xóa/hủy thao tác, hiển thị ở dòng phụ nếu dùng LCD 20x4.

Một số màn hình trạng thái khác:

```text
CUA:MO THANHCONG
DONG SAU 5 GIAY
```

```text
SAI XAC THUC
LAN:1/3 Sai ma
```

```text
CANHBAO:SAI 3LAN
KHOA TAM 10 GIAY
```

```text
1 THEM VT 2 XOA
3 DOI PIN 4 DEM
```

Trong Admin Menu:

- `1 THEM VT`: thêm vân tay.
- `2 XOA`: xóa vân tay.
- `3 DOI PIN`: đổi PIN/mật khẩu mở cửa bằng keypad, không phải đổi Master PIN.
- `4 DEM`: đếm số vân tay đã lưu trong cảm biến.
- `D:<- THOAT`: bấm `D` để thoát Admin Menu.

## Logic PIR hành lang

PIR chỉ tự tắt đèn nếu đèn được bật bởi PIR. Nếu bật đèn hành lang bằng MQTT (`home/den/hanhlang/set`), hệ thống hiểu đó là bật tay và PIR sẽ không tự tắt.

Logic đang dùng:

- Khi PIR chuyển từ `LOW` sang `HIGH`: bật đèn hành lang.
- Sau `10` giây: nếu đèn đang bật do PIR thì tự tắt.
- Nếu PIR giữ `HIGH` quá lâu do module delay/retrigger/nhiễu, timer không bị reset liên tục nữa, nên đèn không sáng mãi.

Nếu đèn vẫn sáng lâu bất thường, kiểm tra biến trở thời gian trên module PIR. Một số module có núm chỉnh delay, nếu vặn quá cao thì chân OUT giữ `HIGH` rất lâu.

## Admin Menu

- `A`: vào nhập Master PIN.
- Nhập Master PIN rồi bấm `#`: vào Admin Menu.
- `1`: thêm vân tay.
- `2`: xóa vân tay.
- `3`: đổi PIN mở cửa.
- `4`: xem số lượng vân tay.
- `D`: thoát Admin Menu.
- `*`: hủy/xóa thao tác đang nhập.
- `#`: xác nhận.

## Ghi chú về Archive

Thư mục `Archive/` chỉ để giữ các bản cũ trên máy local. Các file này không cần push lên GitHub.

Các bản cũ gồm:

- `Admin_BaoDong_NoEmail_V2_5.ino`: bản lưu V2.5 trước khi chuyển sang MQTT.
- `Admin_ThongBao_NoEmail_V2_4.ino`: bản admin cũ hơn.
- `TiengViet_Blynk_5s_V2_3.ino`: bản Việt hóa, gửi Blynk mỗi 5 giây.
- `GasState_Blynk_NoEmail_V2_1.ino`: bản tập trung vào logic gas.
- `Blynk_NoEmail_CoBan_V2.ino`: bản Blynk cơ bản.
- `Refactor_BatTatModule_V3.ino`: bản thử nghiệm refactor.
- `Email_BaoDong_V3_CoSecret.ino`: bản có email, không nên chia sẻ vì chứa thông tin nhạy cảm cũ.
