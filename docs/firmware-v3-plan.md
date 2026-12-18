# Kế hoạch firmware ESP32 V3.0 — MQTT + Blynk qua app C#

Ngày chốt: 08/12/2026. Tài liệu này là kế hoạch triển khai firmware V3.0, đã duyệt.

## Context

Khi lập kế hoạch, firmware V2.5 dùng Blynk để báo trạng thái và nhận lệnh. Sketch hiện tại là **V3.0-S6c**, đã triển khai MQTT qua Mosquitto và biên dịch thành công ngày 18/12/2026. Phần cấu hình qua USB và đệm sự kiện trên flash vẫn là kế hoạch. [Sketch hiện tại](../firmware/SmartHome_ESP32/SmartHome_ESP32.ino) · [Hướng dẫn vận hành](../firmware/README.md)

- **App C# trên laptop tại nhà là trung tâm**: mọi lệnh (khuôn mặt, giọng nói, nút trên app, Blynk) đều qua bộ điều phối của app trước khi xuống ESP32 qua MQTT (Mosquitto cục bộ).
- **Blynk là giao diện điều khiển từ xa**: app C# đọc nút bấm và cập nhật trạng thái qua HTTPS API.
- **Firmware bỏ Blynk SDK**, chỉ nói MQTT. Không có HiveMQ bridge trong giai đoạn này; "điều khiển từ xa" = điện thoại → Blynk cloud → app C# → MQTT → ESP32.
- **Nút V0 trên Blynk** gửi yêu cầu mở cửa mà không hỏi lại PIN. Bộ điều phối vẫn chuyển lệnh qua MQTT và ESP32 vẫn kiểm tra hạn lệnh, khóa tạm.

Ngoài việc đổi giao thức, quá trình đọc code phát hiện 5 bug thật ảnh hưởng trực tiếp tới các kịch bản thực nghiệm trong báo cáo.

Nguồn đối chiếu: [Đặc tả chức năng §4.1, §6, §8](../%C4%90%E1%BA%B7c%20t%E1%BA%A3%20ch%E1%BB%A9c%20n%C4%83ng%20%E2%80%93%20Nh%C3%A0%20th%C3%B4ng%20minh%20%28App%20desktop%20C%23%20%2B%20ESP32%29.md), [CLAUDE.md mục 6, 8](../CLAUDE.md).

---

## 0. Kiến trúc đã chốt (sơ đồ)

```
Điện thoại/web ◄──► Blynk Cloud ◄── HTTPS ──► App C# tại nhà ◄──► Mosquitto ◄──► ESP32
```

App C# kết nối Blynk theo hai chiều. Trạng thái hiển thị lấy từ bản tin ESP32 gửi qua Mosquitto.

- **Chiều ESP32 → Blynk (hiển thị):** app C# đọc trạng thái từ Mosquitto, rồi cập nhật widget Blynk qua HTTPS. Dashboard hiển thị trạng thái gần nhất app đã phản chiếu.
- **Chiều Blynk → ESP32 (nút bấm)**. App C# đọc V0 và V4–V7 qua HTTPS, chuyển lệnh qua bộ điều phối rồi gửi vào `home/den/*/set`, `home/quat/set` hoặc `home/cua/set`. ESP32 gửi trạng thái về app để cập nhật dashboard.
- Trạng thái thật duy nhất nằm trên Mosquitto (retained). App C# chỉ phản chiếu lên Blynk.

**Ngoại lệ V0** chỉ áp dụng cho bước nhập PIN. App vẫn dùng bộ điều phối và ESP32 vẫn kiểm tra hạn lệnh, khóa tạm.

**Kịch bản 5 (điều khiển qua 4G)** chạy bằng Blynk trên điện thoại: lệnh vào app C# rồi mới xuống ESP32, thời gian đáp ứng đo từ lúc bấm đến lúc relay chạy — gồm cả chặng qua Blynk cloud.

---

## 1. Mốc tham chiếu V2.5 trước khi chuyển sang MQTT

Các số dòng và hành vi dưới đây thuộc bản V2.5 tại thời điểm lập kế hoạch.

| Khối | Dòng | Nhiệm vụ |
|---|---|---|
| Cấu hình | 41–91 | Pinout, hằng thời gian, ngưỡng gas |
| Đối tượng | 93–120 | 2 LCD, DHT, Servo, Preferences, AS608, Keypad |
| Trạng thái cửa | 122–144 | Buffer PIN, đếm sai, khoá tạm, state machine Admin 7 chế độ |
| Gas | 151–159 | `AN_TOAN → CANH_BAO → THONG_GIO`, đếm 2 lần vượt ngưỡng |
| `ghiLog` | 183 | In Serial, format `[millis][MODULE] nội dung` |
| Buzzer | 213–237 | Còi gas + đột nhập, bíp xác nhận phím |
| LCD cửa | 252–351 | 9 màn hình, PIN hiển thị `***` |
| Cửa | 354–432 | `moCua()`, tự đóng 5 s, sai xác thực, khoá tạm 10 s |
| Vân tay Admin | 434–553 | Thêm/xoá/đếm, blocking tới 38 s |
| Keypad | 555–777 | Dispatch phím theo `cheDoCua` |
| Vân tay user | 780–804 | Nhận diện, mở cửa |
| Quạt + Gas | 806–878 | Logic ưu tiên gas thắng lệnh app |
| Relay đèn | 930–1000 | 3 đèn, nút chạm, PIR |
| Blynk | 1002–1054 | V0/V4–V7 nhận lệnh, V1–V3 gửi định kỳ |
| Khởi tạo | 1056–1166 | Tắt relay → LCD → DHT → servo → AS608 → WiFi/Blynk |
| `loop` | 1191 | 5 hàm xử lý + đồng bộ Blynk |

**Phải giữ nguyên (chạy đúng, đã kiểm chứng trên mạch):**
- Relay luôn tắt khi boot (`khoiTaoChanIO` đặt mức OFF trước `pinMode`).
- Gas xử lý hoàn toàn tại chỗ, không phụ thuộc mạng.
- Khoá tạm chặn cả keypad lẫn vân tay.
- Gas luôn thắng lệnh quạt từ app (`quatAppMuonBat` lưu lại lệnh, gas xong mới trả).
- Menu Admin tại cửa bằng Master PIN.
- PIR bật đèn hành lang 10 s, nút chạm bật/tắt đèn.

---

## 2. Các điểm cần xử lý khi chuyển sang V3.0

### C1. Đặt sai vân tay một lần → khoá tạm ngay
`xuLyVanTay()` (dòng 780) gọi `getImage()` mỗi vòng `loop`. Ngón tay còn trên cảm biến thì `getImage()` trả `OK` liên tục, `fingerFastSearch()` fail liên tục → `soLanSai` +1 mỗi ~600 ms → chạm ngưỡng 3 trong chưa tới 2 giây. Người dùng đặt sai một lần bị khoá 10 s + hú còi.

Thiếu bước chờ `FINGERPRINT_NOFINGER` trước khi cho lần thử kế tiếp.

**Ảnh hưởng kịch bản 2 và 6** (người lạ, tài khoản khách) — số liệu "số lần sai" trong báo cáo sẽ sai hoàn toàn.

### C2. `soLanSai` không bao giờ hết hạn
Chỉ reset trong `moCua()` và `xuLyKhoaTam()`. Sai 2 lần hôm nay + sai 1 lần mai → khoá. Không có cửa sổ thời gian.

### C3. Giữ khóa tạm khi thêm lệnh mở cửa qua MQTT
V2.5 chặn `V0` khi đang khóa tạm trước khi gọi `moCua()`. Handler MQTT của V3.0 cần giữ điều kiện đó và bảo đảm lệnh từ xa không xóa trạng thái khóa tạm.

### C4. `dat*()` return sớm khi giá trị không đổi
`datQuatHut()` (dòng 808): `if (quatHut == bat) return;`. Với MQTT retained, ESP32 reboot → broker giữ `state` cũ, ESP32 phải publish lại lúc kết nối. Nếu publish nằm trong hàm này thì bị bỏ qua đúng lúc cần nhất.

### C5. Chặn `loop()` 38 giây khi thêm vân tay
`choLayAnhVanTay()` (dòng 441) chạy `while` + `delay(30)` tới 15 s × 2 + 8 s. Trong lúc đó không đọc gas, không PIR, không `mqtt.loop()`. Blynk keepalive dài nên chưa lộ; MQTT keepalive 15 s sẽ mất kết nối giữa chừng.

### S6a. Log nạp PIN và log keypad trong V2.5
- Dòng 243 đã đổi thành `Da nap PIN mo cua`. ESP32 vẫn đọc PIN cửa từ `Preferences`, và log lúc khởi động chỉ báo đã nạp.
- Dòng 751 vẫn in từng phím để test keypad. Các phím bấm khi nhập PIN cũng hiện trên Serial.

---

## 3. Định dạng log và lưu sự kiện dự kiến

Phần này mô tả hướng phát triển log và đệm sự kiện trên flash. Sketch hiện tại đã gửi cảnh báo gas và đột nhập qua `home/canhbao` khi broker kết nối. Đệm LittleFS và gửi lại sau khi kết nối lại thuộc S6d.

### Vấn đề của format hiện tại
```
[123456][CUA] Mo cua - Van tay ID 3
```
- `millis()` reset về 0 mỗi lần nạp, không đối chiếu được với giờ trong CSDL khi thực nghiệm.
- Môi trường in mỗi 2 s = **43.200 dòng/ngày**, chôn mất sự kiện cửa/gas thật.
- Không có mức độ — "mở cửa thành công" và "Master PIN sai" cùng định dạng, không lọc được.
- Module không can lề (`CUA` vs `MOI_TRUONG`), khó đọc.
- Log và app không cùng nguồn: sự kiện chỉ đi Serial.

### Format mới
```
[14:32:07.482][I][CUA  ] OPENED  method=pin      by=local   result=OK
[14:32:11.005][W][CUA  ] DENIED  method=pin      count=2/3  result=FAIL
[14:32:14.310][E][GAS  ] ALARM   gas=1920       action=fan+buzzer
```
Chưa có giờ (NTP chưa sync) thì tự lùi về `+12.345` (giây từ lúc boot).

### Ba tầng, không gộp
| Tầng | Ghi ở đâu | Nội dung | Bật/tắt |
|---|---|---|---|
| Debug | Serial (USB) | Mọi thứ, kể cả từng lần đọc cảm biến | `#define LOG_DEBUG` |
| Bền vững | SQLite trên laptop (app C#) | Sự kiện cửa, cảnh báo, nhật ký lệnh, cảm biến 1 phút | Luôn bật (phía app) |
| Đệm mất mạng | LittleFS trên ESP32 | Chỉ sự kiện cửa + cảnh báo, vòng tròn ~200 bản ghi | `#define LOG_SUKIEN_FILE` |

### Vì sao không ghi hết ra file trên ESP32
1. **Không có chân cho thẻ SD** — pinout đã dùng gần hết GPIO.
2. **Flash có tuổi thọ ghi** ~100.000 lần/sector. Cảm biến mỗi 2 s = 43.200 lần/ngày → hỏng flash sau hơn 2 ngày. Sự kiện ~100/ngày thì dùng được hàng chục ngày.
3. **Ghi flash chặn `loop()`** 10–50 ms, xoá sector 20–40 ms → dễ rớt MQTT.
4. **Hai nguồn sự thật** — app đã có bảng `nhat_ky_lenh` và `canh_bao`.

### Vì sao vẫn cần đệm LittleFS
Kịch bản 8 (rút Internet) và 9 (rút điện ESP32) hỏi "lúc mất mạng chuyện gì xảy ra". Không có đệm thì mở cửa bằng vân tay lúc mất Wi-Fi **biến mất khỏi báo cáo** — mà đó chính là điều cần chứng minh (an toàn tại chỗ vẫn chạy).

### Một cửa duy nhất
```cpp
void phatSuKien(const char* ma, const char* chiTiet, char muc) {
    ghiLog(muc, "CUA", ...);        // Serial nếu LOG_DEBUG
    luuSuKienVaoFlash(...);          // LittleFS nếu LOG_SUKIEN_FILE
    publishJson(TOPIC_CUA_SK, ...);  // MQTT nếu đang kết nối
}
```
Serial và app không bao giờ lệch nhau. Đệm đầy thì xoá bản ghi cũ nhất (FIFO).

---

## 4. Phạm vi V3.0

| # | Hạng mục | Mốc V2.5 | Phạm vi kế hoạch V3.0 | Rủi ro |
|---|---|---|---|---|
| 1 | Bỏ Blynk SDK, thêm MQTT | `Blynk.run()`, `BLYNK_WRITE` | `PubSubClient`, `mqtt.loop()` | Chạm mọi chỗ publish — phải tách `publishTrangThai()` khỏi `datX()` (C4). Dashboard Blynk do app C# lo (ngoài phạm vi firmware) |
| 2 | Cấu hình Wi-Fi và MQTT | Wi-Fi lấy từ cấu hình lúc biên dịch | S6b dùng cấu hình thử. Khi có màn C#, cấu hình Wi-Fi và địa chỉ broker qua USB theo [mục 9](#9-cấu-hình-mạng-v30-và-demo) | Thử sai mật khẩu, hủy và khởi động lại |
| 3 | Master PIN | Khai báo trong `.ino` | Giữ tại vị trí hiện tại | Giữ luồng vào Admin hiện có |
| 4 | Hạn lệnh mở cửa | Không có | ESP32 kiểm tra `ts` với cửa sổ 10 giây | **Cần NTP** |
| 5 | Xác thực mở cửa trên app | Không có app C# | Nút mở cửa trên app yêu cầu mật khẩu tài khoản. MQTT dùng `cmd`, `by`, `ts` | ESP32 kiểm tra hạn lệnh và khóa tạm |
| 6 | Từ xa không xoá khoá tạm | `moCua()` xoá | `moCua(lyDo, nguon)`; nguồn REMOTE không reset | Sửa C3 |
| 7 | Sự kiện JSON | Blynk event | `home/canhbao` đã có. Topic sự kiện cửa thuộc kế hoạch S6d | App phụ thuộc format |
| 8 | Online/offline | `Blynk.connected()` | Last Will + `home/esp32/status` | Bắt buộc cho MK02, kịch bản 9 |
| 9 | NTP | Không | SNTP 3 dòng | Thêm ~2 s lúc boot |
| 10 | `WiFi.setSleep(false)` | Không bật | Bật | Giảm 100–500 ms độ trễ — số liệu "thời gian đáp ứng" đẹp hơn |
| 11 | Log có giờ và mức | `[millis][MODULE]` | Hướng phát triển sau S6a, chưa xếp mốc | Cần đối chiếu các nơi ghi log nếu triển khai |
| 12 | Log nạp PIN | Dòng 243 đã đổi thành `Da nap PIN mo cua` | Giữ log từng phím để test keypad | Kiểm tra Serial khi khởi động và khi bấm phím |
| 13 | Sửa C1, C2 | — | Chờ nhấc tay; cửa sổ 3 phút | Đổi hành vi cửa → **test lại kịch bản 2, 6** |
| 14 | Cấu trúc sketch | Một file `.ino` và header cấu hình hiện có | Giữ cấu trúc hiện tại | Cài Wi-Fi qua USB theo mục 9 |

### Bảng topic MQTT trong sketch hiện tại
| Topic | Chiều | Nội dung | Retained |
|---|---|---|---|
| `home/esp32/status` | ESP32 → app | `online`/`offline` (Last Will) | Có |
| `home/den/phongkhach/set` `/state` | hai chiều | `ON`/`OFF` | state: có |
| `home/den/phongngu/set` `/state` | hai chiều | `ON`/`OFF` | state: có |
| `home/den/hanhlang/set` `/state` | hai chiều | `ON`/`OFF` | state: có |
| `home/quat/set` `/state` | hai chiều | `ON`/`OFF` | state: có |
| `home/cua/set` | app → ESP32 | `{"cmd":"OPEN","by":"<tên đăng nhập>","ts":...}` | Không |
| `home/cua/state` | ESP32 → app | `MO`/`DONG` | Có |
| `home/cua/ketqua` | ESP32 → app | Kết quả xử lý lệnh mở cửa | Không |
| `home/cua/pin/set` | app → ESP32 | Yêu cầu đổi PIN, xem phần S6c | Không |
| `home/cua/pin/ketqua`, `home/cua/pin/sukien` | ESP32 → app | Kết quả đổi PIN hoặc thông báo PIN đổi tại keypad | Không |
| `home/moitruong` | ESP32 → app | `{"t":28.5,"h":70,"gas":900,"gas_state":"AN_TOAN"}` mỗi 5 s | Có |
| `home/canhbao` | ESP32 → app | `{"type":"GAS","ts":...}` hoặc `{"type":"DOT_NHAP","ts":...}`; `ts` = 0 khi chưa có giờ NTP. App lấy gas từ `home/moitruong`, ở đây chỉ dùng `DOT_NHAP` | Không |

Các bản tin do ESP32 phát qua PubSubClient dùng QoS 0. Bản tin cảnh báo không được lưu để gửi lại khi mất kết nối. Cơ chế xác nhận và gửi lại cảnh báo thuộc phần mở rộng S6d.

---

## 5. Thứ tự triển khai

Các lát firmware giữ tên S6a–S6d. MQTT cho đèn, quạt, cửa và đổi PIN của S6b/S6c đã có trong sketch và đã qua biên dịch. Các bước kiểm chứng bên dưới dùng khi nạp và thử trên mạch. S6d còn phần đệm và gửi lại sự kiện. [Kế hoạch sprint](../CLAUDE.md#7-kế-hoạch-sprint)

### Lát 1 — S6a: log lúc nạp PIN
- **Đầu vào:** sketch V2.5 và Serial Monitor ở `115200`.
- **Đã sửa trong mã nguồn:** đổi duy nhất dòng 243 thành log `Da nap PIN mo cua`. Giữ log từng phím, Master PIN, cấu hình Wi-Fi/Blynk và định dạng Serial như hiện tại.
- **Đầu ra cần kiểm tra trên mạch:** reset và thấy thông báo khi nạp PIN mà không thấy giá trị PIN tự in ra. Bấm từng phím để test keypad và nhập PIN đúng để kiểm tra cửa vẫn mở. Lượt sửa mới đối chiếu mã nguồn, chưa thử trên ESP32.

### Lát 2 — S6b: MQTT cho đèn và quạt
- Dùng Mosquitto trên laptop và cấu hình thử cho ESP32. Cho cả hai vào hotspot điện thoại 2,4 GHz và dùng IP laptop làm địa chỉ broker. Màn hình cài Wi-Fi qua USB sẽ làm cùng app C# ở A4-05.
- Sketch dùng `PubSubClient` với `WiFiClient` và đặt bộ đệm qua `mqtt.setBufferSize(256)`.
- `ketNoiMQTT()`: Last Will `home/esp32/status = offline`, connect, publish `online` retained.
- Tách `publishTrangThai()` ra khỏi `datDen*/datQuatHut` → gọi ở cuối mỗi hàm (sửa C4).
- Gọi `mqtt.loop()` trong `loop()`. Chuyển luồng đăng ký vân tay sang xử lý không chặn để MQTT, đọc gas và cập nhật còi/quạt tiếp tục chạy (C5).
- `setSleep(false)`.
- Subscribe 4 topic `set` + callback gọi đúng hàm sẵn có.
- `home/moitruong` mỗi 5 s (thay `dongBoBlynkDinhKy`).

**Kiểm chứng:** dùng MQTT Explorer bật/tắt đèn và quạt, đối chiếu relay với bản tin `state`. Rút kết nối Internet trong khi hotspot vẫn hoạt động và thử lại. Nếu ngắt Wi-Fi của ESP32, broker báo `offline`.

### Lát 3 — S6c: cửa qua MQTT và kiểm tra an toàn

**Epic chốt 13/12/2026 (thay các gạch đầu dòng cũ bên dưới nếu khác):**

| # | Story | Làm ở | Tiêu chí đạt |
|---|---|---|---|
| 1 | ESP32 lấy giờ NTP (UTC+7) | Firmware | Serial in giờ; chưa có giờ thì từ chối lệnh từ xa (`CHUA_CO_GIO`) |
| 2 | `home/cua/set` `{"cmd":"OPEN","by":"...","ts":<epoch giây>}` | Firmware | Hợp lệ thì mở; `ts` lệch quá 10 s thì bỏ (`TRE`); đang khóa tạm thì bỏ (`KHOA_TAM`) |
| 3 | Báo `home/cua/state` (`MO`/`DONG`, retained) và `home/cua/ketqua` `{"by":..,"kq":..}` | Firmware | Mở, đóng, bị từ chối đều có tin báo |
| 4 | Admin đổi PIN chung qua `home/cua/pin/set` `{"old":"<PIN cũ hoặc Master>","new":"...","by":"...","ts":...}`, kết quả ở `home/cua/pin/ketqua` | Firmware | Keypad dùng PIN mới, còn sau reset; PIN không in ra log, không trả về |
| 5 | Nút mở cửa trên app hỏi mật khẩu tài khoản của người dùng, kiểm tra quyền | App C# (A3-04) | Khách bị chặn; sai mật khẩu ghi log |

**Bổ sung 13/12 – chuẩn hóa PIN:**
- Hai PIN đều lưu trong `Preferences` của ESP32: PIN cửa (`pin_user`, 3–8 số) và PIN admin/Master (`pin_admin`, 4–8 số). Giá trị trong code chỉ dùng lần đầu. Đổi PIN không cần nạp lại code. Hai PIN không được trùng nhau.
- Đổi qua `home/cua/pin/set` `{"loai":"CUA"|"ADMIN","old":..,"new":..,"by":..,"ts":..}`. PIN cửa chấp nhận `old` là PIN cửa cũ hoặc PIN admin; PIN admin chỉ chấp nhận PIN admin cũ. Kết quả `home/cua/pin/ketqua` `{"by":..,"loai":..,"kq":..}`.
- Sai `old` qua MQTT tính vào số lần sai, 3 lần thì khóa tạm như keypad.
- Keypad vẫn đổi được: menu Admin `3` đổi PIN cửa, `5` đổi PIN admin (dự phòng khi mất mạng). Đổi tại keypad thì ESP32 gửi `home/cua/pin/sukien` `{"loai":..,"nguon":"KEYPAD"}` (không kèm PIN) để app đánh dấu PIN đã lưu không còn khớp.
- Nếu quên PIN cửa, người có Master PIN có thể dùng nó để xác thực khi đổi PIN cửa. App gửi yêu cầu đổi, còn PIN được firmware lưu trong `Preferences` trên ESP32. Nạp lại sketch thông thường vẫn giữ dữ liệu `Preferences`.

Quyết định: app hỏi mật khẩu tài khoản riêng của từng người (không hỏi PIN chung); PIN chung chỉ dùng ở keypad. Lệnh từ xa không mang PIN. JSON parse thủ công (không thêm ArduinoJson). Lệnh từ xa không reset `soLanSai`/khóa tạm.
- Đồng bộ NTP và kiểm tra thời gian đã hợp lệ trước khi xử lý hạn lệnh mở cửa.
- `home/cua/set` nhận JSON có `cmd`, `by` và `ts`. Firmware kiểm tra giờ NTP, hạn lệnh và khóa tạm.
- Tách `moCua(lyDo, nguon)` — `nguon REMOTE` **không** reset `dangKhoaTam` (sửa C3).
- Sửa C1: thêm trạng thái chờ nhấc tay (`FINGERPRINT_NOFINGER`), `CHONG_DOI_VAN_TAY = 1500`.
- Sửa C2: `HoiHanDiemSai` — 3 phút không sai thì reset `soLanSai`.
- Phát trạng thái ở `home/cua/state` và kết quả lệnh ở `home/cua/ketqua`.
- **Đặt PIN mở cửa từ app (Cài đặt)**. Admin gửi yêu cầu qua `home/cua/pin/set` với PIN cửa hiện tại hoặc PIN admin. ESP32 lưu PIN mới vào `Preferences` và trả mã kết quả qua `home/cua/pin/ketqua`. Khi thử trên mạch, kiểm tra keypad nhận PIN mới, từ chối PIN cũ và giữ PIN sau khi reset.

**Kiểm chứng:** kịch bản 6 (khách cố mở cửa) và 10 (lệnh cũ). Đặt sai vân tay 1 lần → không khoá.

### Lát 4 — S6d: sự kiện và đệm flash

Phần gửi cảnh báo trực tiếp qua `home/canhbao` đã triển khai. Các mục dưới đây mô tả kế hoạch xử lý sự kiện và gửi lại sau khi kết nối lại.
- `ArduinoJson` dựng payload sự kiện; `phatSuKien()` một cửa cho Serial + flash + MQTT.
- `LittleFS`: file nhị phân, mỗi bản ghi ~80 byte, con trỏ đầu/cuối, FIFO.
- Khi kết nối lại, gửi lại sự kiện cửa qua `home/cua/sukien` và cảnh báo qua `home/canhbao`. Chỉ xóa bản ghi sau khi có xác nhận theo cơ chế giao nhận đã chọn.
- `home/canhbao` cho gas + đột nhập (thay Blynk event).

**Kiểm chứng:** rút Wi-Fi → mở cửa bằng vân tay → cắm lại → app nhận sự kiện trễ.

**Có thể cắt lát 4 nếu sát ngày** — không ảnh hưởng chức năng khác.

---

## 6. Câu hỏi đã chốt

| Hạng mục | Chốt |
|---|---|
| Kiến trúc tổng | App C# trung tâm; Blynk đứng ngoài chỉ là màn hình: ESP32 → MQTT → app → HTTP → Blynk, và nút Blynk → app → MQTT → ESP32. App phản chiếu trạng thái thực do ESP32 báo |
| Firmware | Bỏ Blynk SDK, chỉ nói MQTT với Mosquitto trên laptop |
| Broker | Mosquitto cục bộ (TCP thường). Không có HiveMQ bridge giai đoạn này |
| Nút V0 trên Blynk | Miễn PIN. Vẫn kiểm tra hạn lệnh và khóa tạm. |
| NTP | Có |
| Token thiết bị | **Không** — dựa vào PIN + mật khẩu broker |
| Xác thực lệnh mở cửa | Nút mở cửa trong app yêu cầu mật khẩu tài khoản. Lệnh MQTT mở cửa dùng `cmd`, `by`, `ts`. PIN dùng cho keypad và quy trình đổi PIN. |
| Log | Hiện có Serial và SQLite trên app. Đệm sự kiện LittleFS là kế hoạch S6d. |
| Cấu hình V3.0 | Hiện dùng `secrets.h` trên ESP32. Token Blynk lưu ở phía app. Cấu hình mạng qua USB là kế hoạch tại [mục 9](#9-cấu-hình-mạng-v30-và-demo). |
| Cấu trúc sketch | Giữ một file `.ino` chính và giữ Master PIN ở vị trí hiện tại |

**Lưu ý cho báo cáo:** nút V0 trên Blynk gửi yêu cầu qua bộ điều phối mà không có bước nhập lại mật khẩu tài khoản. Firmware kiểm tra hạn lệnh và khóa tạm cho yêu cầu mở cửa qua MQTT.

---

## 7. Kiểm chứng tổng thể

| Test | Cách làm | Kỳ vọng |
|---|---|---|
| S6a: log nạp PIN và keypad | Reset, xem Serial rồi bấm thử từng phím và thử PIN đúng theo [hướng dẫn kiểm tra firmware](../README.md#cách-test-nhanh) | Có log `Da nap PIN mo cua` khi khởi động, từng phím vẫn hiện và PIN đúng vẫn mở cửa |
| MQTT 2 chiều | MQTT Explorer publish `set` | Relay đổi, `state` đổi |
| Retained sau reboot | Reboot ESP32 | App đọc `state` đúng ngay, không cần chờ |
| Online/offline | Rút điện ESP32 | Broker báo `offline` trong ≤ 2×keepalive |
| Lệnh cũ bị bỏ | Publish `ts` cũ 10 s | Cửa **không** mở, log `DENIED reason=stale` |
| PIN sai trong payload | Publish `pin` sai | Cửa không mở, log `DENIED reason=bad_pin` |
| Nút V0 trên Blynk | Bấm mở cửa khi hệ thống sẵn sàng, sau đó thử lại khi cửa đang khóa tạm | Lần đầu cửa mở mà không hỏi PIN. Lần sau yêu cầu bị từ chối. |
| Gas khi đang đăng ký vân tay | Mô phỏng tín hiệu vượt ngưỡng trong lúc chờ lấy ảnh vân tay | Còi và quạt phản ứng theo chu kỳ đọc gas. |
| Vân tay sai 1 lần | Đặt sai, giữ ngón tay | Chỉ tính 1 lần sai, không khoá |
| Từ xa không xoá khoá | Khoá tạm → publish OPEN | Cửa không mở, khoá vẫn còn |
| Đệm mất mạng | Rút Wi-Fi, mở cửa bằng vân tay, cắm lại | App nhận sự kiện trễ |

---

## 8. Sprint nhỏ cho phần firmware

Ngày của từng mốc và trạng thái hiện tại xem ở [CLAUDE.md mục 0 và 7](../CLAUDE.md). Bảng dưới chỉ ghi việc và đầu ra.

| Lát firmware | Việc | Thử ở sprint | Demo được khi xong |
|---|---|---|---|
| S6a | Đổi log nạp PIN, giữ log keypad và cấu hình V2.5 | A3-01 | Log khởi động, keypad và mở cửa trên ESP32 vẫn đúng |
| S6b | MQTT cho đèn/quạt, thử với MQTT Explorer | A3-01 | Relay và `state` khớp, điều khiển được khi mất Internet nếu mạng nội bộ còn hoạt động |
| S6c | Lát 3: cửa qua MQTT + NTP + đổi PIN + sửa C1/C2/C3 | A3-01, A3-06 | Lệnh cũ bị bỏ, sai vân tay không khoá oan |
| S6d | Lát 4: sự kiện JSON + đệm LittleFS | A4-07 (cắt nếu trễ) | Mất Wi-Fi mở cửa vẫn có lịch sử khi cắm lại |

Phần app C# (A1–A5) xem ở CLAUDE.md mục 7.

Kiểm tra đầu ra của từng mốc trước khi triển khai mốc kế tiếp.

## 9. Cấu hình mạng V3.0 và demo

Sketch V3.0-S6c hiện lấy Wi-Fi và `MQTT_BROKER_IP` từ `secrets.h`. Khi đổi mạng hoặc địa chỉ broker, sửa cấu hình rồi nạp lại sketch. Token Blynk được cấu hình trong app C#. [Các bước cấu hình hiện tại](../README.md#cấu-hình-wi-fi-và-mqtt)

Phần bật/tắt, quét và đổi Wi-Fi qua USB dưới đây là phương án dự kiến.

### Đầu vào và cách áp dụng

- **Bật hoặc tắt Wi-Fi của ESP32:** kết nối mạch qua USB, chọn cổng COM trong app C# và dùng công tắc **Wi-Fi**. Khi bật, ESP32 thử kết nối mạng đã lưu. Khi tắt, ESP32 ngắt Wi-Fi và MQTT, giữ lại cấu hình mạng. USB vẫn dùng được để bật Wi-Fi trở lại. Keypad, vân tay và cảnh báo gas tiếp tục hoạt động tại chỗ.
- **Quét và đổi mạng:** khi Wi-Fi được bật, bấm **Quét Wi-Fi** để ESP32 tìm mạng 2,4 GHz. Chọn mạng hoặc nhập tên thủ công, nhập mật khẩu rồi bấm **Kết nối**. ESP32 báo kết quả về app và chỉ lưu mạng mới khi kết nối thành công. Nếu nhập sai hoặc bấm **Hủy**, giữ cấu hình đã lưu và thử quay lại mạng cũ nếu có.
- **Lưu cấu hình trên ESP32:** lưu mạng đã kết nối thành công và trạng thái bật/tắt qua cả lần mất điện. Khi khởi động, ESP32 chỉ tự vào mạng đã lưu nếu Wi-Fi đang bật. Nạp firmware có hỗ trợ cấu hình qua USB một lần. Sau đó bật, tắt, quét và đổi Wi-Fi trong app C# mà không cần mở Arduino IDE, build hay nạp lại.
- **Mosquitto:** chọn cách tìm broker phù hợp với mạng. App C# trên laptop có thể dùng `localhost`. ESP32 dùng địa chỉ laptop mà nó truy cập được trên mạng nội bộ. Broker và tường lửa Windows cần cho phép kết nối MQTT từ ESP32.
- **Blynk:** trên V3.0, nhập và lưu token trong app C# trên laptop. ESP32 giữ thông tin Wi-Fi và MQTT. Màn hình báo riêng trạng thái **USB**, **Wi-Fi**, **MQTT** và **Blynk** để biết lỗi nằm ở bước nào.

### Chọn mạng cho phương án cấu hình qua USB

| Mạng | ESP32 tìm Mosquitto thế nào |
| --- | --- |
| Điện thoại phát hotspot 2,4 GHz | Luồng demo chính. Laptop kết nối vào hotspot. Trên app C#, chọn **Quét Wi-Fi** để ESP32 tìm hotspot điện thoại, rồi nhập mật khẩu qua USB. Bản đầu dùng IP của laptop trên hotspot làm địa chỉ Mosquitto. |
| ESP32 và laptop dùng chung router | Làm như với hotspot điện thoại. ESP32 kết nối Wi-Fi của router và dùng IP của laptop để tới Mosquitto. |
| Laptop phát hotspot 2,4 GHz | Phương án tùy chọn. Trong trường hợp này, ESP32 có thể lấy gateway Wi-Fi làm địa chỉ laptop. Thử bật hotspot Windows trước vì máy có thể cần mạng nguồn. |

Quét Wi-Fi chỉ tìm tên mạng để ESP32 kết nối. Sau khi cả ESP32 và laptop đã vào chung mạng, ESP32 vẫn cần địa chỉ Mosquitto trên laptop. Khi điện thoại phát hotspot, gateway là điện thoại. Nếu IP laptop thay đổi, bản đầu cập nhật địa chỉ broker trong app. Có thể bổ sung mDNS sau để ESP32 tự tìm IP nếu mạng cho phép. Khi Wi-Fi của ESP32 đang bật và dùng lại hotspot đã lưu, ESP32 tự kết nối bằng thông tin đã lưu.

### Đầu ra và kiểm tra

- **S6b:** cho laptop và ESP32 vào cùng hotspot điện thoại. Dùng MQTT Explorer trên laptop để thử đèn/quạt và đối chiếu trạng thái MQTT với relay. Kiểm tra lại khi mất Internet nhưng hotspot vẫn hoạt động.
- **A4-05, khi có màn cấu hình C#:** qua USB, bật Wi-Fi, quét và đổi sang hotspot điện thoại. Thử nhập sai mật khẩu hoặc hủy để xác nhận cấu hình cũ vẫn còn. Rút điện bật lại để kiểm tra ESP32 tự vào mạng đã lưu khi Wi-Fi bật. Tắt Wi-Fi trong app, khởi động lại và xác nhận Wi-Fi vẫn tắt. Bật lại qua USB, kiểm tra ESP32 kết nối lại mạng cũ. Cập nhật địa chỉ broker nếu IP laptop thay đổi.
- **Kiểm tra Blynk:** mất Internet thì dữ liệu Blynk tạm ngừng cập nhật. App C# vẫn điều khiển nội bộ nếu ESP32 tới được Mosquitto. Có Internet lại thì kiểm tra dashboard cập nhật trở lại. Khi mất cả Wi-Fi, kiểm tra keypad, vân tay và cảnh báo gas tại chỗ.
