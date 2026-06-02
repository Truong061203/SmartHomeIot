# Hướng dẫn hiểu và test bản Production

File chính:

`Production.ino`

Bản này là bản đang dùng để nạp cho ESP32. Code đã gom đủ các phần: cửa thông minh, keypad, vân tay, Blynk, cảm biến môi trường, cảnh báo gas, đèn, quạt hút, PIR, LCD và còi báo động.

## Luồng chạy tổng quát

Khi ESP32 khởi động, hàm `setup()` chạy một lần:

- Mở Serial Monitor tốc độ `115200`.
- Ghi lại thời điểm khởi động bằng `thoiDiemKhoiDong`.
- Đọc PIN mở cửa đã lưu trong bộ nhớ `Preferences`.
- Khởi tạo chân GPIO, relay, buzzer, PIR, touch.
- Khởi tạo 2 LCD I2C.
- Khởi tạo DHT11.
- Khởi tạo servo cửa.
- Kiểm tra cảm biến vân tay AS608.
- Kết nối WiFi và Blynk.
- Kêu còi ngắn 1 lần để báo hệ thống đã sẵn sàng.

Sau đó `loop()` chạy lặp liên tục:

- `Blynk.run()`: giữ kết nối Blynk.
- `xuLyKhoaTam()`: xử lý khóa tạm nếu nhập sai quá nhiều.
- `xuLyKeypad()`: đọc bàn phím 4x4.
- `xuLyVanTay()`: đọc vân tay.
- `dongCuaTheoTimer()`: tự đóng cửa sau khi mở đủ thời gian.
- `xuLyMoiTruong()`: đọc DHT11 và MQ2.
- `capNhatLCDMoiTruong()`: cập nhật LCD môi trường.
- `xuLyNutChamDen()`: xử lý nút cảm ứng đèn.
- `xuLyPIRHanhLang()`: bật/tắt đèn hành lang theo PIR.
- `dongBoBlynkDinhKy()`: gửi dữ liệu cảm biến lên Blynk.
- `capNhatCoiBaoDong()`: bật/tắt còi theo trạng thái cảnh báo.

## Cấu hình phần cứng

| Thiết bị | Chân ESP32 | Ghi chú |
| --- | --- | --- |
| DHT11 | GPIO 4 | Đọc nhiệt độ, độ ẩm |
| MQ2 | GPIO 35 | Đọc analog khí gas |
| PIR | GPIO 34 | Phát hiện chuyển động hành lang |
| Touch phòng khách | GPIO 36 | Bật/tắt đèn phòng khách |
| Touch phòng ngủ | GPIO 39 | Bật/tắt đèn phòng ngủ |
| Relay quạt hút | GPIO 5 | Điều khiển quạt |
| Relay đèn phòng khách | GPIO 18 | Đèn phòng khách |
| Relay đèn hành lang | GPIO 19 | Đèn hành lang |
| Relay đèn phòng ngủ | GPIO 23 | Đèn phòng ngủ |
| Servo cửa | GPIO 2 | Đóng/mở cửa |
| Buzzer | GPIO 15 | Còi báo động |
| I2C SDA | GPIO 21 | LCD I2C |
| I2C SCL | GPIO 22 | LCD I2C |
| AS608 RX/TX | GPIO 16/17 | Vân tay qua Serial2 |

Hiện tại `RELAY_ACTIVE_LOW = true`, nghĩa là relay loại kích mức thấp. Nếu relay bị ngược bật/tắt, đổi dòng này thành `false`.

## Cấu hình quan trọng

- PIN mở cửa mặc định: `123`.
- Master PIN vào Admin Menu: `9999`.
- Sai tối đa: `3` lần.
- Khóa tạm sau khi sai quá nhiều: `10` giây.
- Cửa tự đóng sau: `5` giây.
- Đèn hành lang giữ sáng sau PIR: `10` giây.
- Quạt hút chạy thêm sau khi gas an toàn: `30` giây.
- Đọc cảm biến mỗi: `2` giây.
- Gửi Blynk mỗi: `5` giây.
- Ngưỡng gas báo động: `1800`.
- Ngưỡng gas hết cảnh báo: `1500`.

## Keypad dùng như thế nào

Ở chế độ người dùng:

- Nhập số rồi bấm `#`: kiểm tra PIN mở cửa.
- Bấm `*`: xóa phần PIN đang nhập.
- Bấm `A`: vào màn hình nhập Master PIN.
- Nếu nhập sai PIN/vân tay quá 3 lần, hệ thống khóa tạm 10 giây và gửi báo động Blynk.

Ở Admin Menu:

- `A`: từ màn hình thường vào nhập Master PIN.
- Nhập `9999` rồi bấm `#`: vào Admin Menu.
- `1`: thêm vân tay theo ID.
- `2`: xóa vân tay theo ID.
- `3`: đổi PIN mở cửa.
- `4`: xem số lượng vân tay đang lưu.
- `D`: thoát Admin Menu.
- `*`: hủy thao tác đang nhập.
- `#`: xác nhận thao tác.

## Blynk đang dùng gì

| Virtual Pin | Chức năng |
| --- | --- |
| `V0` | Nút mở cửa |
| `V1` | Nhiệt độ |
| `V2` | Độ ẩm |
| `V3` | Giá trị MQ2 |
| `V4` | Đèn phòng khách |
| `V5` | Đèn hành lang |
| `V6` | Đèn phòng ngủ |
| `V7` | Quạt hút |
| `V8` | Trạng thái cửa |

Bản này dùng Blynk Event `bao_dong` để gửi cảnh báo. Các trạng thái `V9`, `V10` đã bỏ để giảm số lần gửi message.

## Các chức năng chính

### 1. Cửa thông minh

Các hàm liên quan:

- `moCua(...)`: mở servo, cập nhật LCD, gửi trạng thái cửa lên Blynk.
- `dongCuaTheoTimer()`: sau 5 giây tự đóng cửa.
- `xuLyKeypad()`: mở cửa bằng PIN.
- `xuLyVanTay()`: mở cửa bằng vân tay.
- `xuLySaiXacThuc(...)`: tăng số lần sai, khóa tạm nếu sai quá nhiều.

Cách test:

1. Mở Serial Monitor `115200`.
2. Nạp code và chờ LCD hiện màn hình chờ.
3. Nhập `123#` trên keypad.
4. Servo phải mở 90 độ.
5. Sau khoảng 5 giây, servo tự về vị trí đóng.
6. Nhập sai 3 lần để kiểm tra khóa tạm và còi/báo động.

### 2. Admin Menu

Các hàm liên quan:

- `vaoCheDoNhapMaster()`: chuyển sang màn hình nhập Master PIN.
- `hienThiAdminMenu()`: hiển thị menu quản trị.
- `themVanTayTheoID(...)`: thêm vân tay theo ID.
- `xoaVanTayTheoID(...)`: xóa vân tay theo ID.
- `luuPINMoCua(...)`: lưu PIN mới vào `Preferences`.

Cách test đổi PIN:

1. Bấm `A`.
2. Nhập `9999#`.
3. Bấm `3`.
4. Nhập PIN mới, ví dụ `456#`.
5. Nhập lại `456#`.
6. Thoát bằng `D`.
7. Test mở cửa bằng `456#`.
8. Rút nguồn, cấp lại nguồn, test lại `456#` để xác nhận PIN đã lưu.

Cách test thêm vân tay:

1. Bấm `A`, nhập `9999#`.
2. Bấm `1`.
3. Nhập ID, ví dụ `1#`.
4. Làm theo hướng dẫn LCD: đặt tay, nhấc tay, đặt lại.
5. Thoát Admin.
6. Dùng vân tay đó để mở cửa.

### 3. Cảnh báo gas và quạt hút

Các hàm liên quan:

- `xuLyMoiTruong()`: đọc DHT11 và MQ2.
- `xuLyTrangThaiGas()`: chuyển trạng thái gas.
- `datQuatHut(...)`: bật/tắt quạt hút.
- `capNhatCoiBaoDong()`: bật còi khi cảnh báo.

Logic gas:

- `GAS_AN_TOAN`: bình thường.
- Nếu MQ2 >= `1800`, chuyển sang `GAS_CANH_BAO`, bật quạt, bật còi, gửi Blynk Event `bao_dong`.
- Khi MQ2 <= `1500`, chuyển sang `GAS_THONG_GIO`, quạt vẫn chạy thêm.
- Sau 30 giây thông gió, quay về `GAS_AN_TOAN`.

Cách test:

1. Mở Serial Monitor.
2. Quan sát dòng log `MOI_TRUONG` có `Gas=...`.
3. Tạo khí gần MQ2 để giá trị tăng.
4. Khi vượt ngưỡng, quạt hút phải bật và LCD báo `CANH BAO`.
5. Khi gas giảm dưới ngưỡng an toàn, LCD chuyển `THONG GIO`.
6. Sau 30 giây, nếu an toàn, quạt tắt hoặc quay về trạng thái app đã đặt.

### 4. Đèn phòng khách và phòng ngủ bằng touch

Các hàm liên quan:

- `xuLyNutChamDen()`
- `datDenPhongKhach(...)`
- `datDenPhongNgu(...)`

Cách test:

1. Sau khi vừa khởi động, chờ ít nhất 3 giây vì code bỏ qua touch lúc mới boot.
2. Chạm touch phòng khách: relay GPIO 18 đổi trạng thái.
3. Chạm lại: relay đổi về trạng thái cũ.
4. Chạm touch phòng ngủ: relay GPIO 23 đổi trạng thái.
5. Quan sát Blynk `V4`, `V6` cập nhật theo trạng thái đèn.

### 5. Đèn hành lang bằng PIR

Các hàm liên quan:

- `xuLyPIRHanhLang()`
- `datDenHanhLang(...)`

Cách test:

1. Di chuyển trước cảm biến PIR.
2. Đèn hành lang GPIO 19 bật.
3. Nếu không còn chuyển động, sau 10 giây đèn tắt.
4. Blynk `V5` phải cập nhật theo trạng thái đèn.

### 6. Blynk

Các hàm liên quan:

- `khoiTaoWiFiBlynk()`
- `dongBoTrangThaiBanDauLenBlynk()`
- `dongBoBlynkDinhKy()`
- `BLYNK_WRITE(V0/V4/V5/V6/V7)`

Cách test:

1. Mở Serial Monitor xem WiFi có kết nối không.
2. Trên Blynk, bấm `V0`: cửa mở rồi nút tự trả về 0.
3. Bật/tắt `V4`, `V5`, `V6`: đèn đổi trạng thái.
4. Bật/tắt `V7`: quạt đổi trạng thái nếu không có cảnh báo gas.
5. Xem `V1`, `V2`, `V3` có cập nhật mỗi 5 giây không.

Lưu ý: khi đang cảnh báo gas hoặc đang thông gió, app không được tắt quạt ngay. Code sẽ lưu lệnh app vào `quatAppMuonBat`, nhưng vẫn ưu tiên bật quạt để xử lý gas.

## Thứ tự test khuyến nghị

1. Test nguồn, Serial Monitor và LCD.
2. Test relay bằng Blynk `V4`, `V5`, `V6`, `V7`.
3. Test keypad mở cửa bằng `123#`.
4. Test servo tự đóng sau 5 giây.
5. Test touch đèn.
6. Test PIR hành lang.
7. Test DHT11 và MQ2 trên LCD/Serial/Blynk.
8. Test cảnh báo gas.
9. Test Admin đổi PIN.
10. Test thêm/xóa vân tay.

## Lỗi thường gặp

- Relay bật/tắt ngược: đổi `RELAY_ACTIVE_LOW`.
- LCD không hiện: kiểm tra địa chỉ `0x26`, `0x27`, dây SDA/SCL.
- Không kết nối Blynk: kiểm tra WiFi, token, template ID.
- Vân tay không nhận: kiểm tra dây TX/RX có bị cắm ngược không.
- Touch tự kích lúc khởi động: code đã bỏ qua 3 giây đầu; nếu vẫn bị, kiểm tra nguồn và chống nhiễu.
- MQ2 báo gas sai: cần làm nóng cảm biến và chỉnh lại `NGUONG_GAS_BAT_CANH_BAO`, `NGUONG_GAS_TAT_CANH_BAO` theo thực tế.
