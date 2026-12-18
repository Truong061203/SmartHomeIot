# Firmware ESP32

Sketch hiện tại là **V3.0-S6c**, giao tiếp MQTT với Mosquitto trên mạng nội bộ. Blynk được tích hợp qua ứng dụng C# trên laptop. [Sketch SmartHome_ESP32.ino](SmartHome_ESP32/SmartHome_ESP32.ino)

## Biên dịch và nạp

1. Mở sketch trong Arduino IDE, chọn board ESP32 phù hợp với ESP32-WROOM-32U và giữ nguyên tên thư mục `SmartHome_ESP32`. Cài các thư viện PubSubClient, LiquidCrystal_I2C, Keypad, ESP32Servo, Adafruit Fingerprint và DHT.
2. Tạo `secrets.h` từ `secrets.example.h` nếu chưa có. Điền Wi-Fi 2,4 GHz và `MQTT_BROKER_IP` bằng IP LAN của laptop chạy Mosquitto. Cổng mặc định là `1883`. Đổi Wi-Fi hoặc địa chỉ broker cần sửa `secrets.h` rồi nạp lại sketch. [Cấu hình Wi-Fi và MQTT](../README.md#cấu-hình-wi-fi-và-mqtt)
3. Nạp sketch, mở Serial Monitor ở `115200` và kiểm tra log `[MQTT] Da ket noi` cùng giá trị `online` tại `home/esp32/status`.

## Kiểm tra hoạt động

- Thử bật/tắt đèn và quạt, đối chiếu trạng thái relay với các topic `state` và xem dữ liệu cảm biến ở `home/moitruong`. Firmware cũng nhận lệnh mở cửa và đổi PIN qua MQTT. [Bảng topic MQTT](../README.md#topic-mqtt-s6bs6c)
- Khi mất Wi-Fi hoặc broker, kiểm tra keypad, vân tay, PIR, nút chạm và cảnh báo gas tại chỗ. ESP32 tự thử kết nối lại. Sau khi đổi dây, đối chiếu bảng GPIO trước khi chạy các kịch bản thử. [Bảng chân kết nối](../README.md#chân-kết-nối-phần-cứng) · [Cách test nhanh](../README.md#cách-test-nhanh)
- Xem cách cấu hình dashboard từ xa qua app C#. [Hướng dẫn Blynk](../docs/blynk-dashboard.md)
