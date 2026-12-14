# Firmware ESP32

Chương trình hiện tại nằm tại [SmartHome_ESP32/SmartHome_ESP32.ino](SmartHome_ESP32/SmartHome_ESP32.ino).

Mở file này trong Arduino IDE để biên dịch và nạp cho ESP32-WROOM-32U. Giữ nguyên tên thư mục `SmartHome_ESP32` và tên file `.ino` chính để Arduino IDE nhận đúng sketch.

Firmware V2.5 hiện xử lý cửa, keypad, vân tay, cảm biến môi trường, đèn, quạt, LCD và kết nối Blynk. V3.0 sẽ chuyển firmware sang MQTT với Mosquitto cục bộ; Blynk được app C# phản chiếu để giữ dashboard từ xa. Kiến trúc và thứ tự triển khai xem tại [kế hoạch firmware V3.0](../docs/firmware-v3-plan.md). Cấu hình chân, thư viện và cách kiểm tra được trình bày trong [README chính](../README.md).

V2.5 lấy Wi-Fi/Blynk từ cấu hình lúc biên dịch. Màn hình Wi-Fi qua USB là phần dự kiến của V3.0. Xem [quy trình và kiểm tra khi demo](../docs/firmware-v3-plan.md#9-cấu-hình-mạng-v30-và-demo).

Sau khi lắp PCB hoặc đổi dây, đối chiếu [bảng chân kết nối](../README.md#chân-kết-nối-phần-cứng) và chạy [các bước kiểm tra V2.5](../README.md#cách-test-nhanh).
