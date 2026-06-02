# Ghi chú các bản trong Archive

Thư mục này chứa các bản cũ của dự án. Các file này dùng để đối chiếu lịch sử phát triển, không phải bản chính để nạp hằng ngày.

Bản chính hiện tại nằm ở:

`../Production/Production.ino`

## So sánh nhanh

| File | Vai trò | Nên dùng khi nào |
| --- | --- | --- |
| `Admin_BaoDong_NoEmail_V2_5.ino` | Bản hoàn thiện nhất trước khi tách ra Production | Dùng làm mốc đối chiếu với bản chính |
| `Admin_ThongBao_NoEmail_V2_4.ino` | Bản admin trước V2.5 | Xem lại cách gửi thêm trạng thái cảnh báo lên Blynk |
| `TiengViet_Blynk_5s_V2_3.ino` | Bản Việt hóa, gửi Blynk mỗi 5 giây | Xem cách đặt tên hàm/biến tiếng Việt dễ đọc |
| `GasState_Blynk_NoEmail_V2_1.ino` | Bản tập trung vào trạng thái khí gas | Xem logic gas state machine và ưu tiên còi |
| `Blynk_NoEmail_CoBan_V2.ino` | Bản cơ bản có Blynk, không email | Xem nền tảng ban đầu của hệ thống |
| `Refactor_BatTatModule_V3.ino` | Bản thử nghiệm refactor | Xem cách chia `init...()` và `process...()` sạch hơn |
| `Email_BaoDong_V3_CoSecret.ino` | Bản có gửi email cảnh báo | Chỉ tham khảo ý tưởng email, không nên dùng trực tiếp |

## Các module chung trong nhiều bản

- ESP32-WROOM-32U 38 chân.
- Blynk để điều khiển và xem trạng thái từ app/web.
- DHT11 đọc nhiệt độ và độ ẩm.
- MQ2 đọc khí gas.
- PIR bật đèn hành lang khi có chuyển động.
- Cảm ứng TTP điều khiển đèn phòng khách và phòng ngủ.
- Relay điều khiển quạt hút, đèn phòng khách, đèn hành lang, đèn phòng ngủ.
- Servo đóng/mở cửa.
- Keypad nhập PIN.
- AS608 đọc vân tay.
- Hai LCD I2C: một LCD môi trường, một LCD cửa.
- Buzzer/còi báo động.

## Mapping Blynk thường dùng

- `V0`: mở cửa từ Blynk.
- `V1`: nhiệt độ.
- `V2`: độ ẩm.
- `V3`: giá trị khí gas MQ2.
- `V4`: đèn phòng khách.
- `V5`: đèn hành lang.
- `V6`: đèn phòng ngủ.
- `V7`: quạt hút.
- `V8`: trạng thái cửa.
- `V9`: trạng thái báo gas, chỉ còn ở một số bản cũ.
- `V10`: trạng thái khóa tạm/báo sai xác thực, chỉ còn ở một số bản cũ.

## `Admin_BaoDong_NoEmail_V2_5.ino`

Đây là bản gần nhất với `Production/Production.ino`.

Đặc điểm chính:

- Không dùng email, chỉ báo động qua Blynk Event `bao_dong`.
- Có Admin Menu trên keypad.
- `A`: vào chế độ nhập Master PIN.
- Trong Admin Menu: `1` thêm vân tay, `2` xóa vân tay, `3` đổi PIN mở cửa, `4` xem số lượng vân tay, `D` thoát.
- PIN mở cửa lưu bằng `Preferences`, nên rút điện không bị mất.
- Có trạng thái cửa dạng `enum CheDoCua`.
- Có trạng thái gas dạng `enum TrangThaiGas`: an toàn, cảnh báo, thông gió.
- Có ngưỡng gas bật cảnh báo và ngưỡng gas tắt cảnh báo để tránh bật/tắt liên tục.
- Bỏ `V9` và `V10` để giảm số lần gửi dữ liệu lên Blynk.

Luồng `loop()`:

- Chạy `Blynk.run()` nếu WiFi đã kết nối.
- Xử lý khóa tạm khi nhập sai nhiều lần.
- Xử lý keypad, vân tay và tự đóng cửa theo thời gian.
- Đọc môi trường, cập nhật LCD.
- Xử lý nút cảm ứng đèn và PIR hành lang.
- Đồng bộ dữ liệu Blynk định kỳ.
- Cập nhật còi báo động.

Kết luận: đây là bản nên giữ làm mốc chính nếu cần so sánh với production.

## `Admin_ThongBao_NoEmail_V2_4.ino`

Bản này gần giống V2.5 nhưng còn gửi nhiều trạng thái hơn lên Blynk.

Đặc điểm chính:

- Không dùng email.
- Có Admin Menu như V2.5.
- Có lưu PIN bằng `Preferences`.
- Có thêm sự kiện/trạng thái `mo_cua` và `bao_dong`.
- Còn dùng `V9` cho trạng thái gas và `V10` cho trạng thái khóa tạm/cảnh báo sai xác thực.

Khác V2.5:

- V2.4 gửi nhiều thông tin cảnh báo lên Blynk hơn.
- V2.5 giản lược lại, chủ yếu dùng Event `bao_dong` để tiết kiệm message.
- Trong phần khởi tạo relay, V2.4 có vài dòng đặt biến tên cũ như `fanState`, `lightPK`, `lightHL`, `lightPN`; bản V2.5 đã sửa lại theo tên tiếng Việt tương ứng.

Kết luận: chỉ nên tham khảo nếu muốn khôi phục `V9`, `V10` hoặc event mở cửa.

## `TiengViet_Blynk_5s_V2_3.ino`

Bản này là bước chuyển sang cách viết tiếng Việt không dấu cho biến và hàm.

Đặc điểm chính:

- Tên hàm/biến dễ hiểu hơn: `xuLyKeypad`, `xuLyVanTay`, `moCua`, `dongCuaTheoTimer`, `capNhatLCDMoiTruong`.
- Không có Admin Menu.
- PIN mở cửa là hằng số `MAT_KHAU_MO_CUA`, chưa lưu bằng `Preferences`.
- Có Blynk Event mở cửa và báo động.
- Chu kỳ gửi dữ liệu Blynk là 5 giây.
- Có trạng thái gas và quạt hút sau khi gas giảm.

Luồng phù hợp để học:

- Cách chia hàm theo từng chức năng.
- Cách chuyển từ tên tiếng Anh sang tên tiếng Việt dễ đọc.
- Cách đồng bộ Blynk định kỳ thay vì gửi liên tục.

Kết luận: đây là bản dễ đọc để học luồng tổng thể, nhưng thiếu admin và lưu PIN.

## `GasState_Blynk_NoEmail_V2_1.ino`

Bản này tập trung vào xử lý gas rõ hơn các bản đầu.

Đặc điểm chính:

- Có `enum GasState` để tách trạng thái khí gas.
- Có logic ưu tiên còi khi gas hoặc an ninh đang báo động.
- Quạt hút có phân biệt bật tay từ app và bật tự động do gas.
- Khi gas vượt ngưỡng, quạt hút tự bật.
- Khi gas giảm, quạt có thể chạy thêm một thời gian trước khi tắt.
- Chưa có Admin Menu.
- Chưa có lưu PIN bằng `Preferences`.

Kết luận: nên tham khảo nếu muốn hiểu kỹ logic gas/quạt/còi báo động.

## `Blynk_NoEmail_CoBan_V2.ino`

Đây là bản nền tảng cơ bản.

Đặc điểm chính:

- Có Blynk, không dùng email.
- Có keypad, vân tay, servo cửa, DHT11, MQ2, PIR, touch, relay, LCD.
- Logic còn đơn giản hơn các bản sau.
- Gas chủ yếu dùng ngưỡng cảnh báo cơ bản, chưa có state machine rõ như V2.1/V2.3/V2.5.
- Không có Admin Menu.
- Không có lưu PIN bằng `Preferences`.

Kết luận: dùng để xem phiên bản khởi đầu trước khi nâng cấp.

## `Refactor_BatTatModule_V3.ino`

Bản này là hướng thiết kế lại code cho gọn và dễ test.

Đặc điểm chính:

- Có công tắc bật/tắt module bằng `#define`:
  - `ENABLE_BLYNK`
  - `ENABLE_EMAIL`
  - `ENABLE_FINGERPRINT`
- Chia setup thành các hàm `initSerial`, `initPins`, `initLcd`, `initDht`, `initServo`, `initStorage`, `initFingerprint`, `initNetwork`, `initEmail`.
- Chia loop thành các hàm `process...()`: `processBlynk`, `processEnvironmentSensor`, `processGasControl`, `processKeypad`, `processFingerprint`, `processDoorState`, `processBuzzer`, `processEnvLcd`, `processDoorLcd`.
- Có `DoorState` để quản lý trạng thái cửa rõ hơn.
- Có nhiều placeholder để test offline, ví dụ token/mật khẩu chưa điền thật.

Điểm mạnh:

- Cấu trúc sạch hơn.
- Dễ bật/tắt module khi chưa cắm đủ phần cứng.
- Dễ phát triển lâu dài hơn nếu muốn refactor production.

Điểm yếu:

- Chưa phải bản production hoàn chỉnh.
- Một số cấu hình còn là placeholder.
- Logic email chỉ là khung tham khảo.

Kết luận: dùng để học cách tổ chức code, không nên nạp thay production nếu chưa rà lại toàn bộ cấu hình.

## `Email_BaoDong_V3_CoSecret.ino`

Bản này có thêm email cảnh báo qua Gmail SMTP.

Đặc điểm chính:

- Có thư viện `ESP_Mail_Client`.
- Có `SMTPSession smtp`.
- Có hàm `sendEmailAlert(...)`.
- Có cooldown email để tránh gửi quá nhiều.
- Có thể gửi email khi gas hoặc sai xác thực.

Rủi ro:

- File này có chứa thông tin nhạy cảm cũ: email, app password, token và WiFi.
- Không nên commit hoặc chia sẻ file này khi chưa xóa secret.
- Nếu thông tin đã từng bị lộ, nên đổi mật khẩu ứng dụng Gmail và token Blynk.

Kết luận: chỉ dùng để tham khảo cách gửi email, không dùng làm bản chính.

## Nên giữ bản nào?

- Giữ `Production/Production.ino` làm bản chính.
- Giữ `Admin_BaoDong_NoEmail_V2_5.ino` để đối chiếu vì nó gần production nhất.
- Giữ `Refactor_BatTatModule_V3.ino` nếu muốn refactor code sau này.
- Các bản còn lại chỉ cần khi muốn xem lịch sử phát triển hoặc lấy lại một đoạn logic cũ.
