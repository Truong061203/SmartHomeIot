# Hướng dẫn tạo dashboard Blynk (V3.0)

App C# trên laptop kết nối Blynk Cloud qua HTTPS. ESP32 trao đổi lệnh và trạng thái với app qua Mosquitto trên mạng nội bộ.

```
Điện thoại (4G) ◄──► Blynk Cloud ◄── HTTPS ──► App C# ◄──► Mosquitto ◄── MQTT ──► ESP32
```

- App đọc V0 và V4–V7 rồi chờ 1 giây sau mỗi vòng. Giá trị thay đổi được chuyển qua bộ điều phối với nguồn `Remote`. ESP32 kiểm tra hạn lệnh và khóa tạm khi mở cửa. Quạt ưu tiên cảnh báo gas và thông gió.
- App đẩy V1–V3, V4–V8 và V9 lên khi giá trị đổi.
- App gửi event `bao_dong` khi có gas, người lạ hoặc đột nhập.
- Khi app khởi động hoặc kết nối lại Blynk, lần đọc đầu dùng làm mốc. App xử lý các thay đổi ở những lần đọc sau.

## 1. Tạo template và thiết bị

1. Vào blynk.cloud, chọn **Developer Zone → My Templates → New Template**. Tên: `SmartHome`, Hardware: `ESP32` (hoặc Other), Connection: `WiFi`.
2. Tạo các datastream ở mục 2 và event ở mục 3, rồi **Save**.
3. Vào **Devices → New Device → From template**, chọn `SmartHome`.
4. Mở thiết bị, tab **Device info**, chép **Auth Token**.
5. Trên app, vào trang **Kết nối**, dán token vào ô **Token Blynk**, bấm **Kiểm tra**, rồi bấm **Lưu**. App mã hóa token bằng DPAPI khi lưu.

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

- Đặt V0 ở chế độ **Push**. App xử lý khi đọc thấy V0 chuyển sang 1 rồi ghi lại 0 sau khi xử lý. ESP32 kiểm tra hạn lệnh và khóa tạm cho yêu cầu mở cửa từ Blynk.
- Với V4–V7, app tạm hoãn đồng bộ pin vừa nhận lệnh trong 3 giây sau khi bộ điều phối trả kết quả. Khi hết thời gian chờ và app có trạng thái thiết bị, dashboard có thể được cập nhật lại nếu lệnh bị từ chối hoặc ESP32 chưa xác nhận.
- V9 = 1 khi app nối được Mosquitto và ESP32 đang online. Nếu app hoặc laptop tắt, V9 có thể giữ giá trị cuối. Kiểm tra lại trạng thái trực tiếp trong app khi laptop hoạt động.
- Blynk không có datastream đổi PIN. Dùng màn Cài đặt của tài khoản Admin hoặc menu Admin trên keypad.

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
| Đột nhập | "Phát hiện đột nhập". Nguồn: ESP32 gửi `home/canhbao` loại `DOT_NHAP` khi sai PIN/vân tay quá 3 lần. |

Gas → còi và quạt hút vẫn chạy tại chỗ trên ESP32, không phụ thuộc Blynk hay Internet.

## 4. Thử điều khiển từ xa qua 4G (kịch bản 5)

Chuẩn bị: Mosquitto chạy trên laptop, ESP32 online (app trang Tổng quan báo "Đã kết nối"), app có token, trang Kết nối báo Blynk đã kết nối.

1. Tắt Wi-Fi điện thoại, chỉ dùng 4G. Mở app Blynk.
2. Kiểm tra V9 sáng, V1–V3 có số liệu, V8 đúng trạng thái cửa.
3. Bật V4 (đèn phòng khách). Đối chiếu relay với trạng thái hiển thị và ghi thời gian từ lúc chạm đến lúc relay đổi. Khoảng 1–3 giây là mục tiêu thử nghiệm, độ trễ thực tế phụ thuộc mạng và thời gian xử lý từng vòng.
4. Trên app laptop, trang **Lịch sử → Nhật ký lệnh** có dòng mới, nguồn Remote, người gửi `blynk`.
5. Bấm V0: cửa mở, V8 lên 1, sau 5 s cửa tự đóng và V8 về 0.
6. Rút điện ESP32 và kiểm tra V9 về 0 sau khi app phát hiện mất kết nối. Thử V5 với chế độ mô phỏng tắt và kiểm tra lệnh bị từ chối trong nhật ký. Công tắc chỉ được đồng bộ lại khi app có trạng thái thiết bị.
7. Dùng tín hiệu mô phỏng MQ-2 để kích hoạt cảnh báo và kiểm tra thông báo `bao_dong`. Thử kích hoạt lại cùng loại trong 60 giây để kiểm tra giới hạn gửi. [Kịch bản gas trên bàn thử](../README.md#cách-test-nhanh)
8. Đứng một người chưa đăng ký trước webcam: điện thoại nhận thông báo người lạ.
9. Rút mạng laptop khoảng 30 s, bật V6 trên điện thoại, rồi cắm mạng lại: lệnh cũ bị bỏ, đèn không đổi.

Ghi thời gian ở bước 3 và 5 vào bảng chỉ tiêu "lệnh từ xa → relay".
