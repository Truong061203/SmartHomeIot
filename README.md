# Dự án ESP32 Smart Home IoT

Đây là dự án nhà thông minh dùng ESP32. Bản chính để nạp code là:

`firmware/SmartHome_ESP32/SmartHome_ESP32.ino`

## Chức năng chính

- Mở cửa bằng keypad, vân tay hoặc Blynk.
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
- Điều khiển và xem dữ liệu qua Blynk App/Web.

## Cấu trúc thư mục dự án

```text
SmartHomeIot/
├── README.md                       # Tổng quan và hướng dẫn vận hành
├── PROJECT_CONTEXT.md              # Đề bài và hướng phát triển
├── .gitignore
├── firmware/
│   ├── README.md
│   └── SmartHome_ESP32/
│       └── SmartHome_ESP32.ino      # Chương trình nạp ESP32
└── docs/
    ├── README.md                   # Mục lục tài liệu và quy ước đặt tên
    └── course-project/             # Tài liệu đồ án cơ sở ngành
        ├── report.docx
        └── system-analysis-draft.docx
```

Chỉ tạo thư mục khi có nội dung cần lưu. Các phần AI, web, phần cứng và tài liệu tốt nghiệp sẽ bổ sung khi bắt đầu triển khai.

Xem [đề bài và hướng phát triển](PROJECT_CONTEXT.md), [mục lục tài liệu và quy ước đặt tên](docs/README.md).

## Cấu hình WiFi và Blynk

Trong `firmware/SmartHome_ESP32/`, sao chép `secrets.example.h` thành `secrets.h` và điền thông tin WiFi và Blynk của thiết bị:

```cpp
#define BLYNK_AUTH_TOKEN "TOKEN_CUA_THIET_BI"
char ssid[] = "TEN_WIFI_HOAC_HOTSPOT";
char pass[] = "MAT_KHAU_WIFI";
```

Git bỏ qua `secrets.h`. Nếu chưa tạo file này, sketch dùng cấu hình mẫu và chạy ngoại tuyến.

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

Nếu relay bật/tắt ngược, đổi cấu hình:

```cpp
const bool RELAY_ACTIVE_LOW = true;
```

thành:

```cpp
const bool RELAY_ACTIVE_LOW = false;
```

Khi khởi động, code ép tất cả relay về OFF. Riêng MQ2 được bỏ qua 30 giây đầu vì cảm biến gas thường cần ổn định sau khi cấp nguồn; nếu không bỏ qua, giá trị gas có thể cao giả và làm quạt hút bật ngay. Sau thời gian này, gas phải vượt ngưỡng 2 lần đọc liên tiếp thì quạt mới tự bật theo cảnh báo.

## Blynk Virtual Pin

| Virtual Pin | Chức năng |
| --- | --- |
| V0 | Mở cửa |
| V1 | Nhiệt độ |
| V2 | Độ ẩm |
| V3 | Giá trị khí gas |
| V4 | Đèn phòng khách |
| V5 | Đèn hành lang |
| V6 | Đèn phòng ngủ |
| V7 | Quạt hút |
| V8 | Trạng thái cửa |

Bản này dùng Blynk Event `bao_dong` để gửi cảnh báo gas hoặc cảnh báo sai xác thực.

## Cách test nhanh

1. Nạp `firmware/SmartHome_ESP32/SmartHome_ESP32.ino` vào ESP32.
2. Mở Serial Monitor tốc độ `115200`.
3. Kiểm tra LCD sáng và hệ thống kêu còi 1 lần khi khởi động.
4. Nhập `123#` trên keypad để mở cửa.
5. Chờ 5 giây để servo tự đóng cửa.
6. Test Blynk `V4`, `V5`, `V6`, `V7` để bật/tắt đèn và quạt.
7. Di chuyển trước PIR để test đèn hành lang.
8. Chạm touch phòng khách/phòng ngủ để test đèn.
9. Quan sát DHT11 và MQ2 trên LCD, Serial Monitor và Blynk.
10. Test Admin Menu bằng `A`, nhập `9999#`.

Khi kiểm tra WiFi, xem Serial Monitor các dòng dạng:

```text
[WIFI] Ket noi SSID: ...
[WIFI] Da ket noi IP: ...
```

Nếu thấy `Khong ket noi`, kiểm tra lại tên WiFi/mật khẩu và chắc chắn WiFi đó có băng tần `2.4GHz`. ESP32 thường không kết nối được WiFi chỉ phát `5GHz`.

LCD cửa cũng hiển thị trạng thái kết nối lúc khởi động:

```text
WIFI:DANG NOI
ten-wifi
```

```text
WIFI:OK
192.168.x.x
```

```text
BLYNK:OK
Da dong bo app
```

Nếu lỗi:

```text
WIFI:LOI
Chay offline
```

hoặc:

```text
BLYNK:LOI
Chay offline
```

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
- `3 DOI PIN`: đổi PIN/mật khẩu mở cửa bằng keypad, không phải đổi Master PIN `9999`.
- `4 DEM`: đếm số vân tay đã lưu trong cảm biến.
- `D:<- THOAT`: bấm `D` để thoát Admin Menu.

## Logic PIR hành lang

PIR chỉ tự tắt đèn nếu đèn được bật bởi PIR. Nếu bật đèn hành lang bằng Blynk `V5`, hệ thống hiểu đó là bật tay và PIR sẽ không tự tắt.

Logic đang dùng:

- Khi PIR chuyển từ `LOW` sang `HIGH`: bật đèn hành lang.
- Sau `10` giây: nếu đèn đang bật do PIR thì tự tắt.
- Nếu PIR giữ `HIGH` quá lâu do module delay/retrigger/nhiễu, timer không bị reset liên tục nữa, nên đèn không sáng mãi.

Nếu đèn vẫn sáng lâu bất thường, kiểm tra biến trở thời gian trên module PIR. Một số module có núm chỉnh delay, nếu vặn quá cao thì chân OUT giữ `HIGH` rất lâu.

## Admin Menu

- `A`: vào nhập Master PIN.
- `9999#`: vào Admin Menu.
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

- `Admin_BaoDong_NoEmail_V2_5.ino`: bản gần nhất với production.
- `Admin_ThongBao_NoEmail_V2_4.ino`: bản admin cũ hơn.
- `TiengViet_Blynk_5s_V2_3.ino`: bản Việt hóa, gửi Blynk mỗi 5 giây.
- `GasState_Blynk_NoEmail_V2_1.ino`: bản tập trung vào logic gas.
- `Blynk_NoEmail_CoBan_V2.ino`: bản Blynk cơ bản.
- `Refactor_BatTatModule_V3.ino`: bản thử nghiệm refactor.
- `Email_BaoDong_V3_CoSecret.ino`: bản có email, không nên chia sẻ vì chứa thông tin nhạy cảm cũ.
