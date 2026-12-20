# Test case sprint A5

Cách dùng: làm theo thứ tự module từ trên xuống. Mỗi ca ghi **Kết quả thực tế** và **Đạt/Không** ngay khi thử, số đo ghi vào bảng cuối để chép vào báo cáo. Ca nào ESP32 chưa nạp thì chưa được coi là đã kiểm chứng trên mạch.

## Các bước triển khai trước khi test

**Bước 1. Chuẩn bị laptop**
1. Mosquitto: `mosquitto.conf` có `listener 1883` và `allow_anonymous true`, mở cổng 1883 trong Windows Firewall, khởi động dịch vụ Mosquitto.
2. Chạy `ipconfig`, ghi lại IP LAN của laptop (dạng `192.168.x.x`).
3. Laptop và ESP32 dùng cùng một Wi-Fi 2,4 GHz.

**Bước 2. Nạp firmware**
1. Đóng app và Serial Monitor (cổng COM chỉ một chương trình mở được).
2. Arduino IDE mở `firmware/SmartHome_ESP32`, chọn board ESP32 Dev Module, đúng cổng COM, bấm Upload.
3. Mở Serial Monitor 115200: thấy `=== SMART HOME V3.0-S6c MQTT ===`, Wi-Fi có IP, MQTT nối broker.
4. Lưu ý: nếu ESP32 đã từng lưu mạng qua USB thì cấu hình đã lưu được dùng thay cho `secrets.h`. Đổi mạng lúc đó phải làm ở màn Kết nối của app.
5. Đóng Serial Monitor trước khi mở app.

**Bước 3. Sửa `app/SmartHome/appsettings.json` cho test thật**
| Mục | Hiện tại | Đặt khi test | Vì sao |
|---|---|---|---|
| `BoQuaDangNhap` | `true` | `false` | Phải đăng nhập thì mới test được quyền (TC-20, TC-52) |
| `DieuPhoi:CheDoMock` | `true` | `false` | Bật mock thì app vẫn gửi lệnh khi ESP32 offline, kết quả đèn/quạt và mất kết nối sẽ sai |
| `Mqtt:BrokerIp` | `127.0.0.1` | giữ nguyên | App chạy cùng máy với Mosquitto |

**Bước 4. Chạy app**
1. `dotnet run --project app/SmartHome` (hoặc mở `SmartHome.sln` trong Visual Studio, bấm F5).
2. Đăng nhập Admin. Màn Tổng quan phải thấy ESP32 online, có nhiệt độ, độ ẩm, gas.
3. Đảm bảo có ít nhất 1 thành viên đã đăng ký mặt và 1 tài khoản khách.

**Bước 5. Chờ 30 giây sau khi ESP32 khởi động** rồi mới test PIR và gas, vì firmware bỏ qua hai cảm biến này trong 30 giây đầu.

**Bước 6. Test theo các module bên dưới**, ghi kết quả ngay, đo số liệu vào bảng cuối file.

**Bước 7. Sau khi test xong:** đặt lại `appsettings.json` theo ý muốn cho bản demo, báo lại kết quả để sửa lỗi (nếu có) rồi commit.

## M0. Nạp firmware và kết nối

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-01 | ESP32 lên mạng sau khi nạp | Cấp điện, xem Serial | Vào Wi-Fi, nối Mosquitto, app hiện ESP32 online |
| TC-02 | Trạng thái khởi động | Reset ESP32 | Mọi relay tắt, servo đóng, đèn phòng khách không tự sáng |
| TC-03 | Last Will | Rút điện ESP32 | App chuyển offline trong vài giây |
| TC-04 | Nối lại broker | Tắt rồi bật Mosquitto | ESP32 tự nối lại, app online lại, log ghi đúng một cảnh báo lúc mất |
| TC-05 | Chạy offline | Tắt Wi-Fi/router | Cửa vân tay + PIN, gas, đèn chạm, PIR vẫn hoạt động |

## M1. Wi-Fi qua USB (A4-05)

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-06 | Tìm ESP32 | Màn Kết nối → Làm mới cổng | Thấy cổng COM; ESP32 **không bị reset** khi app mở cổng |
| TC-07 | Quét Wi-Fi | Bấm Quét | Danh sách mạng, xếp theo sóng, không trùng tên |
| TC-08 | Kết nối đúng | Chọn mạng, nhập mật khẩu đúng, IP broker đúng | Báo thành công kèm IP, ESP32 online lại **không cần reset** |
| TC-09 | Sai mật khẩu mạng khác | Nhập sai mật khẩu | Báo sai mật khẩu, giữ mạng cũ, vẫn online |
| TC-10 | Đổi mật khẩu cùng SSID (sai) | Mạng đang dùng, mật khẩu sai | Phải báo lỗi, **không lưu**. Nếu báo thành công thì là lỗi đã dự đoán |
| TC-11 | Đổi mật khẩu cùng SSID (đúng) | Mạng đang dùng, mật khẩu đúng | Thành công, vẫn online |
| TC-12 | IP broker sai | Mạng đúng, IP broker sai | Báo không tới broker, giữ cấu hình cũ |
| TC-13 | Giữ sau khi reset | Kết nối thành công rồi reset ESP32 | Vào đúng mạng đã lưu |
| TC-14 | Không làm trễ đóng cửa | Mở cửa rồi bấm Kết nối ngay | Cửa vẫn tự đóng sau khoảng 5 s |

## M2. Cửa (vân tay, PIN, app)

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-15 | Vân tay đúng | Đặt ngón đã đăng ký | Cửa mở, tự đóng sau khoảng 5 s |
| TC-16 | PIN đúng | Nhập PIN trên keypad | Cửa mở |
| TC-17 | Sai PIN 3 lần | Nhập sai liên tiếp | Khóa tạm khoảng 10 s, nhập đúng trong lúc khóa vẫn bị từ chối |
| TC-18 | Mở từ app (Admin) | Bấm mở, nhập mật khẩu tài khoản | Cửa mở, ghi `nhat_ky_lenh` |
| TC-19 | Mở từ app, sai mật khẩu | Nhập sai | Không mở, thông báo tiếng Việt |
| TC-20 | Khách mở cửa (kịch bản 6) | Đăng nhập tài khoản khách, bấm mở | Bị chặn, ghi log |
| TC-21 | Lệnh đến trễ (kịch bản 10) | Gửi lệnh OPEN có `ts` cũ | ESP32 bỏ lệnh, cửa không mở |
| TC-22 | Đổi PIN chung từ Cài đặt | Đổi PIN qua MQTT | PIN mới mở được, PIN cũ không |
| TC-23 | Đổi PIN mặc định | Kiểm tra PIN hiện tại | Không còn là PIN đã lộ trong log |

## M3. Nhận diện khuôn mặt

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-24 | Chủ nhà về (kịch bản 1) | Đứng trước camera | 3 khung liên tiếp ra đúng người, cửa mở, cooldown khoảng 10 s |
| TC-25 | Người lạ (kịch bản 2) | Người chưa đăng ký đứng trước camera | Không mở; khoảng 10 khung người lạ (`SoKhungNguoiLa`) thì cảnh báo; không lưu ảnh người lạ vào `data/faces` |
| TC-26 | Ảnh giả (kịch bản 3) | Ảnh trên điện thoại | Ghi nhận kết quả: chưa có chống giả mạo thì có thể bị nhận, ghi vào hạn chế |
| TC-27 | Mặt nhỏ | Đứng xa, mặt dưới khoảng 80 px | Bị bỏ qua |
| TC-28 | Nhiều người | 2 người cùng khung | Chỉ xét mặt lớn nhất |
| TC-29 | Mất camera | Rút webcam | App báo lỗi tiếng Việt, không treo |
| TC-30 | Đo FAR/FRR | Mỗi người thử nhiều lần ở các ngưỡng | Có bảng số liệu để vẽ đường FAR/FRR |

## M4. Thiết bị (đèn, quạt, PIR)

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-31 | Bật/tắt từng thiết bị từ app | Đèn PK, HL, PN, quạt | Relay đổi đúng, trạng thái app khớp |
| TC-32 | Chạm cảm ứng | (a) Chạm TTP223 phòng khách; (b) chạm PK rồi chạm ngay PN; (c) chạm 5 lần, mỗi lần cách khoảng 0,5 s; (d) giữ tay 3 s; (e) để yên 2 phút | (a) Chạm nhanh rồi nhấc ngay đèn vẫn đổi (**ngay khi chạm**, không cần giữ), app cập nhật; (b) cả 2 đèn đều đổi; (c) đủ 5 lần đổi; (d) chỉ đổi 1 lần, phải nhả tay mới tính lần sau; (e) đèn không tự đổi. Mỗi nút khóa riêng 0,4 s; sau khi relay đổi, cả 2 nút bỏ qua 0,3 s để tránh nhiễu relay |
| TC-33 | PIR | Sau 30 s khởi động, đi qua cảm biến | Đèn hành lang bật khoảng 10 s rồi tắt |
| TC-34 | ESP32 offline | `CheDoMock` = `false`, rút điện ESP32, bật đèn từ app | App báo không gửi được, không giả vờ thành công |

## M5. Gas và cảnh báo

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-35 | Gas vượt ngưỡng | Sau 30 s khởi động, cho khí gas lại gần MQ-2 | 2 lần đọc liên tiếp từ 1800 (mỗi lần cách 2 s): còi và quạt hút bật, cảnh báo hiện trên app |
| TC-36 | Hạ gas | Đưa khí ra xa | Còi kêu ít nhất 10 s; xuống 1500 thì thông gió, quạt chạy thêm khoảng 30 s rồi tắt |
| TC-37 | Gas khi rút Internet (kịch bản 7) | Rút mạng rồi làm TC-35 | Còi và quạt vẫn chạy tại chỗ |
| TC-38 | Cảnh báo gửi sau khi có mạng | Gas lên khi offline rồi cắm lại mạng | Cảnh báo xuất hiện trong lịch sử |
| TC-39 | Blynk bao_dong | Có gas | Điện thoại nhận event bao_dong |

## M6. Giọng nói

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-40 | Không ồn | 20 lệnh mẫu (bật/tắt đèn, quạt, mở cửa) | Ghi tỷ lệ nhận đúng |
| TC-41 | Có ồn (kịch bản 4) | Bật nhạc/TV, 20 lệnh | Ghi tỷ lệ nhận đúng |
| TC-42 | Lệnh mở cửa bằng giọng | Nói mở cửa | Đi qua bộ điều phối và đúng quyền, không mở nếu thiếu quyền |
| TC-43 | Không nói gì / câu lạ | Bấm nói rồi im lặng, nói câu ngoài lệnh | Không phát lệnh, thông báo dễ hiểu |

## M7. Điều khiển từ xa (Blynk, 4G)

| Mã | Việc test | Các bước | Kỳ vọng |
|---|---|---|---|
| TC-44 | Điều khiển qua 4G (kịch bản 5) | Điện thoại tắt Wi-Fi, bật 4G, bật đèn | Relay đổi, ghi nhật ký với nguồn Blynk |
| TC-45 | Mở cửa từ xa | Gửi lệnh mở cửa từ Blynk | Bị chặn theo quy tắc an toàn từ xa |
| TC-46 | Đồng bộ trạng thái | Đổi thiết bị tại chỗ | Dashboard Blynk cập nhật |
| TC-47 | Rút Internet (kịch bản 8) | Rút mạng của laptop | App báo mất kết nối, tại chỗ vẫn chạy, nối lại thì đồng bộ |
| TC-48 | Rút điện/Wi-Fi ESP32 (kịch bản 9) | Rút điện rồi cấp lại | App thấy offline rồi online lại, relay về trạng thái an toàn |

## M8. Lịch sử, log, phân quyền

| Mã | Việc test | Kỳ vọng |
|---|---|---|
| TC-49 | Mỗi lệnh thiết bị có dòng trong `nhat_ky_lenh` | Có mã lệnh `L-xxxx`, nguồn, người gửi, `thoi_gian_ms` |
| TC-50 | Log file | `data/logs/app-*.log` có khung đầu và khung cuối; lỗi vào `loi-*.log` |
| TC-51 | Không lộ bí mật | Tìm PIN, mật khẩu Wi-Fi, token trong log, không thấy |
| TC-52 | Phân quyền | Khách chỉ thấy các màn được phép |

## Bảng số liệu cần ghi cho báo cáo

| Chỉ tiêu | Cách đo | Số đo | Ghi chú |
|---|---|---|---|
| Thời gian mặt → mở cửa | Đồng hồ bấm giờ, 10 lần lấy trung bình | | |
| Thời gian giọng nói → relay | 10 lần | | |
| Thời gian lệnh từ xa → relay (4G) | 10 lần | | |
| Độ chính xác lệnh giọng nói, không ồn | đúng / 20 | | |
| Độ chính xác lệnh giọng nói, có ồn | đúng / 20 | | |
| FAR, FRR theo ngưỡng | bảng nhiều ngưỡng | | |
| Thời gian phát hiện offline | từ lúc rút đến lúc app báo | | |
| Thời gian kết nối lại | từ lúc cắm đến lúc online | | |
