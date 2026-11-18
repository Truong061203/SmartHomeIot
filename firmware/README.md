# Firmware ESP32

Chương trình hiện tại nằm tại [SmartHome_ESP32/SmartHome_ESP32.ino](SmartHome_ESP32/SmartHome_ESP32.ino).

Mở file này trong Arduino IDE để biên dịch và nạp cho ESP32-WROOM-32U. Giữ nguyên tên thư mục `SmartHome_ESP32` và tên file `.ino` chính để Arduino IDE nhận đúng sketch.

Firmware xử lý cửa, keypad, vân tay, cảm biến môi trường, đèn, quạt, LCD và kết nối Blynk. Cấu hình chân, thư viện được dùng, WiFi/Blynk và cách kiểm tra được trình bày trong [README chính](../README.md).

Chỉ bổ sung thư mục thư viện, cấu hình build hoặc kiểm thử khi thực sự triển khai; hiện repo chưa có cấu hình Arduino CLI hay PlatformIO.
