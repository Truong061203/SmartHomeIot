# Firmware ESP32

Sketch hiện tại là **V3.0-S6c**, giao tiếp MQTT với Mosquitto trên mạng nội bộ. Blynk được tích hợp qua ứng dụng C# trên laptop. [Sketch SmartHome_ESP32.ino](SmartHome_ESP32/SmartHome_ESP32.ino)

## Biên dịch và nạp

1. Mở sketch trong Arduino IDE, chọn board ESP32 phù hợp với ESP32-WROOM-32U và giữ nguyên tên thư mục `SmartHome_ESP32`. Cài các thư viện PubSubClient, LiquidCrystal_I2C, Keypad, ESP32Servo, Adafruit Fingerprint và DHT.
2. Tạo `secrets.h` từ `secrets.example.h` nếu chưa có. Điền Wi-Fi 2,4 GHz và `MQTT_BROKER_IP` bằng IP LAN của laptop chạy Mosquitto. Cổng mặc định là `1883`. `secrets.h` chỉ là cấu hình mặc định khi ESP32 chưa lưu mạng nào. Sau khi đã đổi Wi-Fi hoặc địa chỉ broker qua USB ở màn Kết nối của app, ESP32 dùng cấu hình đã lưu; sửa `secrets.h` rồi nạp lại sẽ không đổi được, phải đổi tiếp qua màn Kết nối. [Cấu hình Wi-Fi và MQTT](../README.md#cấu-hình-wi-fi-và-mqtt)
3. Nạp sketch, mở Serial Monitor ở `115200` và kiểm tra log `[MQTT] Da ket noi` cùng giá trị `online` tại `home/esp32/status`.

## Kiểm tra hoạt động

- Thử bật/tắt đèn và quạt, đối chiếu trạng thái relay với các topic `state` và xem dữ liệu cảm biến ở `home/moitruong`. Firmware cũng nhận lệnh mở cửa và đổi PIN qua MQTT. [Bảng topic MQTT](../README.md#topic-mqtt-s6bs6c)
- Khi mất Wi-Fi hoặc broker, kiểm tra keypad, vân tay, PIR, nút chạm và cảnh báo gas tại chỗ. ESP32 tự thử kết nối lại. Sau khi đổi dây, đối chiếu bảng GPIO trước khi chạy các kịch bản thử. [Bảng chân kết nối](../README.md#chân-kết-nối-phần-cứng) · [Cách test nhanh](../README.md#cách-test-nhanh)
- Xem cách cấu hình dashboard từ xa qua app C#. [Hướng dẫn Blynk](../docs/blynk-dashboard.md)

### Dự phòng USB và tự tắt khi mất liên lạc

- Nạp cả sketch và `UsbCauHinh.ino`. Đóng Serial Monitor để app mở được cổng 115200. App ưu tiên MQTT và chờ bản tin mới từ ESP32. Khi mất đường MQTT, app tìm một cổng USB UART đang hoạt động (VID 10C4, 1A86, 0403 hoặc 303A). Nếu có nhiều cổng phù hợp, hãy ngắt các bộ chuyển đổi khác trước khi mở app. Trong một phiên app, kết nối lại cùng số COM.
- ESP32 gửi bản tin môi trường mỗi giây. Nếu broker còn kết nối mà ESP32 im lặng quá 3,2 giây, app thử USB. App gửi `live` khoảng 1,2 giây/lần trên USB và chờ 3 lần đọc lỗi liên tiếp trước khi báo mất kênh. Nếu thiếu phản hồi lệnh, app chỉ đọc lại trạng thái, không phát lại lệnh. Phản hồi có trạng thái 3 đèn, quạt, nhiệt độ, độ ẩm, gas và mã cho lần trao đổi kế tiếp. Lệnh `set` chỉ dùng cho đèn và quạt. Mã này kiểm tra liên lạc hai chiều, không xác thực danh tính. Chỉ cắm USB vào máy tin cậy. Cửa và PIN vẫn cần MQTT.
- Sau 5 phút kể từ lần cuối ESP32 còn kết nối broker hoặc nhận lại mã USB hợp lệ, ESP32 tắt tải thủ công một lần. PIR vẫn quản lý đèn hành lang do chuyển động. Quạt đang cảnh báo hoặc thông gió chạy hết chu trình. Mạng trở lại không tự bật lại các tải. Đóng app khi ESP32 vẫn kết nối broker không kích hoạt tự tắt.
- Kiểm thử trên mạch với `CheDoMock: false`. Dùng nguồn độc lập cho ESP32 khi rút USB. Ngắt Wi-Fi, chờ app báo USB, thử điều khiển và đọc cảm biến. Rút USB, kiểm tra mốc 5 phút và nút cảm ứng sau đó. Thử lại với tín hiệu gas mô phỏng, rồi khôi phục MQTT và đối chiếu trạng thái. Không dùng khí gas thật để thử.
