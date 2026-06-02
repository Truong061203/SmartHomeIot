# Dự án ESP32 Smart Home IoT

Đây là dự án nhà thông minh dùng ESP32. Bản chính để nạp code là:

`Production/Production.ino`

## Chức năng chính

- Mở cửa bằng keypad, vân tay hoặc Blynk.
- Tự đóng cửa bằng servo sau 5 giây.
- Khóa tạm 10 giây nếu nhập sai PIN/vân tay quá 3 lần.
- Admin Menu trên keypad để thêm/xóa vân tay và đổi PIN mở cửa.
- Đọc nhiệt độ/độ ẩm bằng DHT11.
- Đọc khí gas bằng MQ2, bật còi và quạt hút khi vượt ngưỡng.
- Điều khiển đèn phòng khách, hành lang, phòng ngủ bằng relay.
- Bật đèn hành lang theo PIR.
- Bật/tắt đèn phòng khách và phòng ngủ bằng cảm ứng touch.
- Hiển thị trạng thái trên 2 LCD I2C.
- Điều khiển và xem dữ liệu qua Blynk App/Web.

## Cấu trúc cần push lên GitHub

Chỉ cần push các file này:

```text
.gitignore
README.md
Production/Production.ino
```

Không push các file `.ino` trong `Archive/` vì đó là bản cũ và có thể chứa token, mật khẩu WiFi hoặc thông tin email cũ.

## Cấu hình WiFi và Blynk

Trong `Production/Production.ino`, sửa các dòng này theo WiFi hoặc hotspot đang dùng:

```cpp
char ssid[] = "TEN_WIFI_HOAC_HOTSPOT";
char pass[] = "MAT_KHAU_WIFI";
```

Blynk token đang nằm trực tiếp trong code để Arduino IDE có thể nạp ngay. Nếu repo để public, cần đổi token/mật khẩu trước khi push.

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

1. Nạp `Production/Production.ino` vào ESP32.
2. Mở Serial Monitor tốc độ `115200`.
3. Kiểm tra LCD sáng và hệ thống kêu còi 1 lần khi khởi động.
4. Nhập `123#` trên keypad để mở cửa.
5. Chờ 5 giây để servo tự đóng cửa.
6. Test Blynk `V4`, `V5`, `V6`, `V7` để bật/tắt đèn và quạt.
7. Di chuyển trước PIR để test đèn hành lang.
8. Chạm touch phòng khách/phòng ngủ để test đèn.
9. Quan sát DHT11 và MQ2 trên LCD, Serial Monitor và Blynk.
10. Test Admin Menu bằng `A`, nhập `9999#`.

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
ADMIN 1+VT 2-VT
3PIN 4DEM D:OUT
```

Trong Admin Menu:

- `1+VT`: thêm vân tay.
- `2-VT`: xóa vân tay.
- `3PIN`: đổi PIN mở cửa.
- `4DEM`: đếm số vân tay đã lưu.
- `D:OUT`: thoát Admin.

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
