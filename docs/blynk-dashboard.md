# Hướng dẫn tạo dashboard Blynk (V3.0)

ESP32 không nối Blynk nữa. App C# trên laptop là "thiết bị" Blynk, nói chuyện với Blynk cloud qua HTTPS:

```
Điện thoại (4G) ──► Blynk cloud ◄── HTTPS mỗi 1 s ── App C# ──► MQTT ──► ESP32
```

- App đọc V0, V4–V7 mỗi 1 s. Giá trị đổi thì app coi là lệnh từ xa (nguồn `Remote`) và chuyển qua bộ điều phối. Lệnh vẫn bị kiểm tra hạn lệnh, khóa tạm và khóa quạt khi có gas.
- App đẩy V1–V3, V4–V8 và V9 lên khi giá trị đổi.
- App gửi event `bao_dong` khi có gas, người lạ hoặc đột nhập.
- Lúc mở app hoặc khi Internet có lại, app bỏ các lệnh cũ còn trên cloud.

## 1. Tạo template và thiết bị

1. Vào blynk.cloud, chọn **Developer Zone → My Templates → New Template**. Tên: `SmartHome`, Hardware: `ESP32` (hoặc Other), Connection: `WiFi`.
2. Tạo các datastream ở mục 2 và event ở mục 3, rồi **Save**.
3. Vào **Devices → New Device → From template**, chọn `SmartHome`.
4. Mở thiết bị, tab **Device info**, chép **Auth Token**.
5. Trên app, vào trang **Kết nối**, dán token vào ô "Token Blynk" và bấm kiểm tra. App lưu token đã mã hóa (DPAPI) và không ghi token ra log.

Không dán token vào chat, ảnh chụp màn hình hay báo cáo.

## 2. Datastream (Virtual Pin)

| Pin | Tên | Kiểu | Min–Max | Chiều | Widget gợi ý |
|---|---|---|---|---|---|
| V0 | Mở cửa | Integer | 0–1 | Điện thoại → app | Button, chế độ **Push** |
| V1 | Nhiệt độ | Double, đơn vị °C | 0–60 | App → điện thoại | Gauge hoặc Label |
| V2 | Độ ẩm | Double, đơn vị % | 0–100 | App → điện thoại | Gauge hoặc Label |
| V3 | Gas | Integer | 0–4095 | App → điện thoại | Gauge, Chart |
| V4 | Đèn phòng khách | Integer | 0–1 | Hai chiều | Switch |
| V5 | Đèn hành lang | Integer | 0–1 | Hai chiều | Switch |
| V6 | Đèn phòng ngủ | Integer | 0–1 | Hai chiều | Switch |
| V7 | Quạt hút | Integer | 0–1 | Hai chiều | Switch |
| V8 | Trạng thái cửa | Integer | 0–1 (1 = mở) | App → điện thoại | LED hoặc Label |
| V9 | ESP32 online | Integer | 0–1 (1 = online) | App → điện thoại | LED |

Lưu ý:

- V0 phải là Push. App tự trả V0 về 0 sau khi nhận lệnh. Mở cửa từ Blynk không hỏi PIN (đã chốt), nhưng vẫn qua kiểm tra hạn lệnh và khóa tạm trên ESP32.
- Với V4–V7, nếu lệnh bị từ chối (ESP32 offline, quạt đang bị khóa vì gas), app đẩy lại trạng thái thật sau khoảng 3 s, nên công tắc trên điện thoại tự bật lại về đúng trạng thái.
- V9 = 1 khi app nối được Mosquitto và ESP32 đang online. Nếu app hoặc laptop tắt, Blynk giữ giá trị cuối cùng; khi đó xem trạng thái online của chính thiết bị Blynk (laptop).
- Không cần tạo datastream nào để đổi PIN. PIN chỉ đổi được trên app bởi Admin, không đổi từ Blynk.

## 3. Event `bao_dong`

Trong template, tab **Events & Notifications → Add New Event**:

- Event name: `Báo động`, **Event code: `bao_dong`** (phải đúng chữ này).
- Type: `Critical` (hoặc Warning).
- Bật **Send notifications to: Device owner** để điện thoại nhận thông báo đẩy.
- Có thể đặt **Notifications limit** của Blynk; app đã tự giới hạn mỗi loại 1 lần / 60 s.

App gửi event khi:

| Trường hợp | Mô tả gửi kèm |
|---|---|
| Gas chuyển sang Cảnh báo (`CANH_BAO`) | "Gas vượt ngưỡng cảnh báo" |
| Nhận diện ra người lạ, bị từ chối | "Có người lạ trước cửa, đã từ chối" |
| Đột nhập | "Phát hiện đột nhập". **Chưa có nguồn:** firmware chưa gửi `home/canhbao` (lát S6d). |

Gas → còi và quạt hút vẫn chạy tại chỗ trên ESP32, không phụ thuộc Blynk hay Internet.

## 4. Thử điều khiển từ xa qua 4G (kịch bản 5)

Chuẩn bị: Mosquitto chạy trên laptop, ESP32 online (app trang Tổng quan báo "Đã kết nối"), app có token, trang Kết nối báo Blynk đã kết nối.

1. Tắt Wi-Fi điện thoại, chỉ dùng 4G. Mở app Blynk.
2. Kiểm tra V9 sáng, V1–V3 có số liệu, V8 đúng trạng thái cửa.
3. Bật V4 (đèn phòng khách). Bấm giờ từ lúc chạm đến lúc relay kêu. Đạt khi relay đổi trong khoảng 1–3 s (app đọc cloud mỗi 1 s).
4. Trên app laptop, trang **Lịch sử → Nhật ký lệnh** có dòng mới, nguồn Remote, người gửi `blynk`.
5. Bấm V0: cửa mở, V8 lên 1, sau 5 s cửa tự đóng và V8 về 0.
6. Rút điện ESP32: sau vài giây V9 về 0. Bật V5: lệnh bị từ chối và công tắc tự trả về trạng thái cũ.
7. Đưa gas (bật lửa không đánh lửa) gần MQ-2: điện thoại nhận thông báo `bao_dong`. Thử lại ngay: không nhận thêm thông báo trong 60 s.
8. Đứng một người chưa đăng ký trước webcam: điện thoại nhận thông báo người lạ.
9. Rút mạng laptop khoảng 30 s, bật V6 trên điện thoại, rồi cắm mạng lại: lệnh cũ bị bỏ, đèn không đổi.

Ghi thời gian ở bước 3 và 5 vào bảng chỉ tiêu "lệnh từ xa → relay".
