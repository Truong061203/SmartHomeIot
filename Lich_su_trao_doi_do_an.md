# Lịch sử trao đổi với Claude – Đồ án tốt nghiệp Nhà thông minh

Sinh viên: Nguyễn Đan Trường – MSSV 22810440315
Khoảng thời gian: 23/10/2026 → 17/11/2026
Ghi chú: file ghi lại toàn bộ các câu hỏi và nội dung trả lời theo thứ tự thời gian. Câu hỏi giữ gần nguyên văn; câu trả lời được ghi lại đầy đủ ý, lược bỏ phần lặp.

---

## Mục lục
1. [23/10 – Nhận đề tài, yêu cầu ghi thông tin và vẽ luồng](#1-2310--nhận-đề-tài)
2. [15/11 – Website dùng làm gì, app desktop dùng làm gì](#2-1511--website-và-app-desktop)
3. [15/11 – Máy AI trung tâm là gì, nên chọn loại nào](#3-1511--máy-ai-trung-tâm)
4. [15/11 – Vì sao lại gửi lệnh mở khóa xuống ESP32](#4-1511--vì-sao-gửi-lệnh-mở-khóa-xuống-esp32)
5. [15/11 – Giải thích như cho trẻ 10 tuổi, có hình ảnh](#5-1511--giải-thích-cho-trẻ-10-tuổi)
6. [15/11 – Pipeline nhận diện mở cửa](#6-1511--pipeline-nhận-diện-mở-cửa)
7. [15/11 – Tiếp theo cần làm gì](#7-1511--tiếp-theo-cần-làm-gì)
8. [15/11 – 8 câu hỏi: web/app, laptop/Pi, thiết kế nhà, MQTT, train model, ESP32, Scrum, Whiteboard](#8-1511--8-câu-hỏi)
9. [16/11 – Lập kế hoạch sprint bằng Excel](#9-1611--kế-hoạch-sprint-excel)
10. [16/11 – Phần cứng đã làm ở đồ án chuyên ngành](#10-1611--phần-cứng-đã-có-từ-đồ-án-chuyên-ngành)
11. [16/11 – Cập nhật Excel + có nên bỏ breadboard](#11-1611--cập-nhật-excel-và-breadboard)
12. [17/11 – Chỉ còn 1 tháng](#12-1711--chỉ-còn-1-tháng)
13. [17/11 – Sprint 2 làm như thế nào](#13-1711--sprint-2-làm-như-thế-nào)
14. [17/11 – Đã có dự án C# chấm công khuôn mặt](#14-1711--dự-án-c-chấm-công-khuôn-mặt)
15. [17/11 – Thầy cho chọn web hoặc app desktop → chốt C#](#15-1711--chốt-app-desktop-c)
16. [17/11 – Cho Claude/Codex đọc lại toàn bộ bối cảnh](#16-1711--cho-claudecodex-đọc-lại-bối-cảnh)
17. [Danh sách file đã tạo](#17-danh-sách-file-đã-tạo)
18. [Trạng thái hiện tại và việc còn mở](#18-trạng-thái-hiện-tại-và-việc-còn-mở)

---

## 1. 23/10 – Nhận đề tài

**Hỏi:** Đây là đồ án tốt nghiệp tôi được giao, cần ghi các thông tin này, giải thích, vẽ luồng.

Đề tài: *Nhà thông minh xử lý nhận diện bằng khuôn mặt, điều khiển các thiết bị bằng giọng nói, tích hợp AI, có website hoặc app desktop điều khiển các thiết bị.*

Nhiệm vụ được giao:
1. Xây dựng kiến trúc nhà thông minh gồm nhận diện khuôn mặt, điều khiển bằng giọng nói, cảm biến môi trường/an ninh và các tải điện.
2. Hoàn thiện mô-đun AI nhận diện, xử lý lệnh giọng nói và cơ chế phối hợp với bộ điều khiển; xây dựng website/app hiển thị trạng thái và điều khiển thiết bị.
3. Chế tạo mô hình thực nghiệm; đánh giá độ chính xác nhận diện, thời gian đáp ứng lệnh, khả năng xử lý người dùng không hợp lệ và các tình huống mất kết nối.
4. Hoàn thiện chức năng giám sát/điều khiển từ xa qua Internet, lưu dữ liệu, cảnh báo và phân quyền người dùng; thiết lập cơ chế an toàn để lệnh từ xa không gây vận hành nguy hiểm.
5. Thực nghiệm theo các kịch bản làm việc, đánh giá chỉ tiêu kỹ thuật chính; bàn giao sơ đồ, chương trình nguồn, tham số, hướng dẫn vận hành và báo cáo kết quả.

**Trả lời:** Claude tạo tài liệu "Đồ án tốt nghiệp – Nhà thông minh…" (Claude Docs) gồm:
- Thông tin đề tài, giải thích từng nhiệm vụ.
- Kiến trúc 4 tầng: Giao diện (web/app) → Server/cloud (API, CSDL, MQTT broker) → Xử lý trung tâm (AI khuôn mặt, giọng nói, bộ điều phối + lớp an toàn) → Thiết bị (ESP32, cảm biến, relay).
- 5 sơ đồ luồng: nhận diện khuôn mặt mở cửa, điều khiển giọng nói, điều khiển từ xa qua web/app, cảm biến và cảnh báo, xử lý mất kết nối.
- Cơ chế an toàn lệnh từ xa: xác thực + mã hóa, phân quyền theo thiết bị, xác nhận 2 bước cho thiết bị nguy hiểm, lệnh có hạn dùng (timeout), khóa liên động (interlock), trạng thái an toàn mặc định (fail-safe), giới hạn tần suất, ưu tiên điều khiển tại chỗ, ghi nhật ký mọi lệnh.
- Bảng phân quyền Admin / Thành viên / Khách.
- Chỉ tiêu cần đo (độ chính xác, FAR, FRR, độ chính xác giọng nói, thời gian đáp ứng, xử lý người không hợp lệ, mất kết nối) và 10 kịch bản thực nghiệm.
- Danh mục bàn giao và thứ tự làm gợi ý.

---

## 2. 15/11 – Website và app desktop

**Hỏi (comment trong tài liệu):** Website dùng làm gì và app desktop dùng để làm gì, tôi cần hiểu rõ trước khi làm tiếp.

**Trả lời:** Cả hai đều là giao diện để người dùng xem trạng thái và điều khiển nhà, khác nhau ở chỗ dùng ở đâu, ai dùng:
- **Website – dùng từ xa:** mở bằng trình duyệt, cả trên điện thoại, ở đâu có Internet cũng dùng được. Bật/tắt thiết bị, xem cảm biến, nhận cảnh báo, xem lịch sử. Đáp ứng trực tiếp yêu cầu "giám sát/điều khiển từ xa qua Internet".
- **App desktop – dùng tại nhà, trên máy tính:** chạy cạnh máy trung tâm, vẫn chạy khi mất Internet. Phù hợp cho việc quản trị cần thiết bị tại chỗ: đăng ký khuôn mặt, xem camera trực tiếp, chỉnh ngưỡng, quản lý tài khoản.
- Đề tài ghi "website HOẶC app desktop" nên chỉ bắt buộc làm 1.

---

## 3. 15/11 – Máy AI trung tâm

**Hỏi (comment):** Nên chọn loại nào, máy AI ở đây là gì, đóng vai trò gì?

**Trả lời:**
- Máy AI trung tâm là "bộ não" của ngôi nhà. ESP32 chỉ đủ sức bật/tắt relay và đọc cảm biến, không chạy nổi nhận diện khuôn mặt hay giọng nói.
- Vai trò: nhận hình từ camera và chạy AI khuôn mặt; nhận âm thanh và hiểu lệnh; ra quyết định + kiểm tra an toàn; gửi lệnh xuống ESP32 qua MQTT; vẫn chạy khi mất Internet.
- **Hình dung:** ESP32 = tay chân, máy trung tâm = bộ não, server/web = cửa sổ nhìn từ xa.
- So sánh: Raspberry Pi gọn, tiết kiệm điện nhưng AI chậm, cài đặt tốn công; laptop mạnh, code dễ, có sẵn thì không tốn thêm, nhưng cồng kềnh.
- **Khuyên:** dùng laptop có sẵn. Viết code chạy được trên cả hai để sau này chuyển nếu cần.

---

## 4. 15/11 – Vì sao gửi lệnh mở khóa xuống ESP32

**Hỏi:** Đoạn "người này có quyền mở cửa" thì hiểu, sao lại có cái gửi lệnh mở khóa ESP32?

**Trả lời:**
- "Có quyền mở cửa" chỉ là quyết định trên phần mềm. Máy trung tâm không nối trực tiếp với ổ khóa.
- Ổ khóa do ESP32 điều khiển qua relay hoặc servo. Máy trung tâm phải gửi tin MQTT xuống ESP32, ESP32 mới đóng relay để mở khóa.

```
Camera → Máy AI: "Đây là Trường, có quyền"   (bộ não quyết định)
Máy AI → ESP32: lệnh "mở khóa"              (qua Wi-Fi/MQTT)
ESP32 → Relay → Khóa: mở                     (tay chân thực hiện)
ESP32 → Máy AI: "đã mở"                      (báo trạng thái thật)
Sau vài giây ESP32 tự đóng lại
```

Lý do tách qua ESP32: mọi thiết bị điều khiển cùng một cách (đồng nhất); ESP32 nhỏ đặt ngay ở cửa (vị trí); máy trung tâm treo thì ESP32 vẫn giữ cửa khóa (an toàn, fail-safe).

---

## 5. 15/11 – Giải thích cho trẻ 10 tuổi

**Hỏi:** Giải thích như cho đứa trẻ 10 tuổi, có minh họa và hình ảnh thực tế.

**Trả lời:** Mở cửa bằng khuôn mặt giống một người gác cổng:
- **Đôi mắt (camera):** "Có người kìa!"
- **Bộ não (máy AI):** "Trường! Mở đi!"
- **Bàn tay (ESP32 + relay):** "Rõ! Bật relay."
- **Cánh cửa (khóa điện từ):** "Cạch! Mở rồi." Sau đó bàn tay báo lại cho bộ não "đã mở xong".

Các bộ phận thật:
1. **ESP32 – bàn tay biết nghe lời:** bo mạch nhỏ có Wi-Fi, nghe lệnh từ máy AI, chỉ biết làm theo lệnh.
2. **Relay – công tắc tự động:** ESP32 chỉ phát dòng điện yếu (3,3V). Relay như công tắc đèn nhưng được bấm bằng điện, cho dòng 12V chạy sang khóa.
3. **Khóa điện từ (solenoid) – cánh cửa:** có điện thì cuộn dây thành nam châm hút chốt vào, cửa mở; ngắt điện thì chốt bật ra, cửa khóa.

```
Máy AI ~~Wi-Fi~~> ESP32 --dây--> Relay --12V--> Khóa điện từ
(nghĩ)            (nghe lệnh)    (công tắc)     (chốt thụt vào)
```

Điểm hay: loại khóa này mất điện là tự khóa. Bộ não có hỏng thì bàn tay cũng không tự ý mở cửa – đó là "trạng thái an toàn mặc định".

---

## 6. 15/11 – Pipeline nhận diện mở cửa

**Hỏi:** Phần này như một pipeline riêng phải không: nhận đúng khuôn mặt thì gửi tín hiệu cho bộ não ESP rồi kích hoạt relay/servo mở cửa?

**Trả lời:** Đúng là pipeline riêng, nhưng **ESP32 không phải bộ não**, bộ não là máy AI.

```
Camera → Máy AI (nhận mặt + kiểm tra quyền) → gửi lệnh → ESP32 → relay/servo → cửa mở
         └──────── BỘ NÃO: suy nghĩ ────────┘          └── BÀN TAY: làm ──┘
```

- **Relay + khóa điện từ:** giống khóa thật, mất điện tự khóa, an toàn, cần nguồn 12V.
- **Servo:** rẻ, dễ làm, trực quan khi demo, chạy 5V, nhưng không tự khóa khi mất điện, phải lập trình quay về vị trí khóa.
- Nửa đầu pipeline là riêng, nửa sau dùng chung:

```
Khuôn mặt ─┐
Giọng nói ─┼─→ Bộ điều phối + kiểm tra an toàn → MQTT → ESP32 → relay/servo
Web/App   ─┘
```

ESP32 chỉ cần viết code một lần là phục vụ cả ba nguồn lệnh.

---

## 7. 15/11 – Tiếp theo cần làm gì

**Hỏi:** Tôi đã đọc đầy đủ tài liệu, tiếp theo cần làm gì và bám sát được?

**Trả lời:** Trước hết chốt 3 quyết định: website hay app desktop; laptop hay Raspberry Pi; khóa cửa relay + khóa điện từ hay servo. Sau đó làm theo 8 giai đoạn, mỗi giai đoạn có tiêu chí "xong khi":

| # | Giai đoạn | Xong khi |
|---|---|---|
| 1 | Chốt thiết kế + mua linh kiện | Đủ linh kiện, sơ đồ được GVHD đồng ý |
| 2 | ESP32 + MQTT | Gõ lệnh từ máy tính, đèn bật/tắt, thấy số liệu cảm biến |
| 3 | Nhận diện khuôn mặt | Đứng trước camera cửa mở, người lạ thì không |
| 4 | Giọng nói | Nói "bật đèn phòng khách" thì đèn bật |
| 5 | Backend + web/app | Điều khiển được từ điện thoại qua 4G |
| 6 | An toàn + cảnh báo + mất kết nối | Rút mạng/rút điện ESP32 mà vẫn an toàn |
| 7 | Lắp mô hình + thực nghiệm | Có bảng kết quả đầy đủ |
| 8 | Báo cáo + bàn giao | Đủ danh mục bàn giao |

Cách bám sát: mỗi tuần một mốc nhỏ demo được; ghi số liệu ngay từ đầu; chụp ảnh/quay video mỗi giai đoạn; đưa code lên Git từ giai đoạn 2.

---

## 8. 15/11 – 8 câu hỏi

### 8.1 Website hay app desktop – làm gì cụ thể?
AI không nằm trong web hay app; AI chạy riêng, web/app chỉ hiển thị và gửi lệnh.
- **App desktop:** màn hình Trạm cửa (camera, khung mặt + tên, "Người lạ" cảnh báo đỏ), đăng ký khuôn mặt, bảng điều khiển, lịch sử, cài đặt.
- **Website:** gần như cùng chức năng, mở bằng trình duyệt cả trên điện thoại.
- Khi đó đề xuất: website + trang "Trạm cửa". *(Về sau đổi sang app desktop C# – xem mục 15.)*

### 8.2 Laptop hay Raspberry Pi?
| Tiêu chí | Laptop | Raspberry Pi 5 |
|---|---|---|
| Tốc độ AI | Nhanh | Chậm hơn, phải tối ưu |
| Thời gian đáp ứng | Tốt | Kém hơn |
| Chi phí | 0đ nếu có sẵn | Phải mua thêm |
| Dễ code | Rất dễ | Tốn công |
| Gọn trong mô hình | Không | Có |
| Rủi ro demo | Thấp | Cao hơn |

**Chốt: laptop.**

### 8.3 Thiết kế mô hình nhà
| Khu vực | Thiết bị | Kịch bản phục vụ |
|---|---|---|
| Cửa chính | Camera, khóa, PIR, cảm biến cửa | Nhận diện, người lạ, ảnh giả |
| Phòng khách | Đèn, quạt, DHT, micro + loa | Giọng nói, điều khiển từ xa |
| Bếp | MQ-2, còi, quạt hút | Cảnh báo gas, mất mạng |
| Phòng ngủ | Đèn | Phân quyền |
| Hộp kỹ thuật | ESP32, relay, nguồn | Gom dây, dễ sửa |

### 8.4 MQTT là gì?
**Cho trẻ 10 tuổi:** MQTT giống một **bưu điện** giữa nhà, có nhiều hộp thư mang tên ("đèn phòng khách", "khóa cửa", "nhiệt độ"). Ai muốn gửi thì bỏ thư vào đúng hộp; ai muốn nhận thì đăng ký trước với bưu điện; người gửi không cần biết ai nhận.

**Nguyên lý kỹ thuật:**
| Khái niệm | Ví dụ bưu điện | Ý nghĩa |
|---|---|---|
| Broker | Bưu điện | Phần mềm trung gian chuyển tin (Mosquitto, HiveMQ) |
| Topic | Tên hộp thư | Chuỗi phân cấp, vd `home/khach/den/set` |
| Publish | Bỏ thư | Gửi tin lên topic |
| Subscribe | Đăng ký nhận | Nhận mọi tin của topic, có ký tự đại diện `home/#` |
| QoS 0/1/2 | Thư thường / bảo đảm / đúng 1 lần | Lệnh mở cửa dùng QoS 1 |
| Retained | Bưu điện giữ thư mới nhất | Thiết bị vừa kết nối biết ngay trạng thái |
| Last Will | "Di chúc" | Mất kết nối đột ngột → broker tự báo "offline" |
| Keep-alive | Báo "tôi còn sống" | Broker biết thiết bị còn hay mất |

Vì sao chọn MQTT: nhẹ, hợp ESP32; nhiều bên gửi/nhận cùng lúc; có sẵn cơ chế phát hiện mất kết nối.

### 8.5 Dùng model có sẵn hay phải train?
**Không cần train.** Pipeline: (1) phát hiện mặt (YuNet/RetinaFace/MediaPipe); (2) trích đặc trưng thành dãy số – embedding (ArcFace/InsightFace, SFace); (3) đăng ký 5–10 ảnh/người; (4) so khớp theo ngưỡng. Việc chính là thực nghiệm chọn ngưỡng, vẽ FAR/FRR. Điểm cộng: chống giả mạo (chớp mắt). Giọng nói cũng dùng model có sẵn (PhoWhisper/Whisper).

### 8.6 ESP32 loại nào, khi nào vẽ bản vẽ nhà?
ESP32 DevKit (WROOM-32), 30 hoặc 38 chân. Camera dùng webcam USB cắm laptop, không cần ESP32-CAM. Bản vẽ mặt bằng + sơ đồ đấu dây làm ngay trong Sprint 1.

### 8.7 Có nên làm theo Scrum?
Có, Scrum rút gọn cho 1 người: product backlog (scrum lớn) chia thành epic → sprint 1–2 tuần, mỗi sprint một mục tiêu demo được → sprint review chính là buổi gặp GVHD. Bỏ daily standup và các vai trò.

### 8.8 Whiteboard là gì?
Một loại tài liệu dạng bảng trắng dán giấy note: mỗi sprint một cột, mỗi việc một tờ note, xong thì kéo sang ô "Xong". Dùng để nhìn tổng thể tiến độ.

---

## 9. 16/11 – Kế hoạch sprint Excel

**Hỏi:** Nên triển khai vào Excel theo dạng như ảnh mẫu (Mục tiêu, Thời gian, Tiến độ, bảng Mã/Story/Task/Phụ trách/Priority/Ước lượng/Tình trạng) cho có goal.

**Trả lời:** Tạo file `Ke_hoach_Sprint_Do_an_Nha_thong_minh.xlsx` gồm 3 sheet:
- **Sprint:** mỗi sprint một khối theo đúng mẫu; Phụ trách/Priority/Tình trạng là danh sách thả xuống có màu; đổi sang Done thì tiến độ tự tính theo ngày công.
- **Backlog:** 16 user story (US-01 → US-16), mỗi story gắn với nhiệm vụ NV1–NV5 và sprint.
- **Tổng quan:** bảng sprint với mục tiêu, ngày bắt đầu/kết thúc tự tính, tiến độ từng sprint và toàn đồ án.

---

## 10. 16/11 – Phần cứng đã có từ đồ án chuyên ngành

**Hỏi:** Tôi đã làm phần cứng dạng breadboard chạy ESP32 ở đồ án chuyên ngành và có tài liệu (gửi kèm `SmartHome_ESP32.ino`, `report.docx`, `system-analysis-draft.docx`).

**Trả lời – những gì đã có:**
| Hạng mục | Đã có | Mức độ |
|---|---|---|
| Cảm biến | DHT11, MQ-2 (máy trạng thái An toàn → Cảnh báo → Thông gió), PIR, TTP223 | Xong |
| Tải điện | Relay 4 kênh (quạt hút, 3 đèn), servo cửa, còi | Xong |
| An toàn tại chỗ | Gas → còi + quạt hút ngay trên ESP32; khởi động tắt hết relay; cửa tự đóng sau 5 s | Rất tốt |
| Xác thực | Vân tay AS608 + PIN, sai 3 lần khóa tạm, menu Admin | Xong, dùng làm dự phòng |
| Điều khiển từ xa | Blynk | Cần thay |
| Tài liệu | Tổng quan, lý thuyết linh kiện, bảng IO, nguồn, pinout, lưu đồ | Tái sử dụng được |

Mục 1.5.2 "Giới hạn" của báo cáo cũ (chưa có camera, AI, CSDL/máy chủ, giọng nói) chính là phạm vi đồ án tốt nghiệp → câu chuyện "phát triển tiếp từ hướng mở rộng" khi bảo vệ.

**Phần phải làm mới:** bộ não trên laptop; thay Blynk bằng MQTT + giao diện riêng (Blynk không tự thiết kế CSDL/phân quyền được); cửa mở bằng khuôn mặt qua topic `home/cua/khoa/set` gọi hàm `moCua()` sẵn có, giữ vân tay/PIN dự phòng; lớp an toàn lệnh từ xa; thực nghiệm + mô hình hoàn chỉnh.

**Lưu ý trong code/tài liệu:**
- Bảo mật: file `.ino` chứa mật khẩu Wi-Fi và Blynk token; log in PIN ra Serial; Master PIN viết cứng → tách sang `secrets.h`, bỏ in PIN.
- Mở cửa từ Blynk (V0) không cần xác nhận → đúng kiểu "lệnh từ xa nguy hiểm", dùng làm vấn đề của phiên bản cũ trong báo cáo.
- ESP32 gần hết GPIO (keypad chiếm 8 chân) → muốn thêm thiết bị thì cần ESP32 thứ 2.
- GPIO2 (servo) và GPIO12 (keypad) là chân strapping, nghi đầu tiên nếu thỉnh thoảng không boot.
- Tài liệu lệch code: khóa tạm 60 s vs 10 s; Email đã bỏ; quạt theo nhiệt độ chưa có.

---

## 11. 16/11 – Cập nhật Excel và breadboard

**Hỏi:** Cập nhật đi. Mạch đang là mạch cắm thì có nên thay đổi không?

**Trả lời:**
- Excel cập nhật: phần đã làm ở đồ án chuyên ngành đánh dấu Done, ghi chú "Kế thừa ĐACN"; S1–S2 viết lại quanh firmware V2.5; thêm task chuyển mạch sang mạch cố định.
- **Breadboard:** giữ trong lúc còn sửa code, đổi chân; **chuyển sang mạch cố định trước khi lắp mô hình**, vì dây cắm lỏng là nguyên nhân lỗi số 1 khi demo, số liệu đo cần ổn định, và hội đồng đánh giá tính hoàn thiện.
- Khuyên dùng **PCB đục lỗ** (rẻ, 1–2 ngày): hàn header cái để cắm module, terminal vít cho dây ra thiết bị, tách nguồn servo/relay hoặc thêm tụ 470–1000 µF gần servo (SG90 hút dòng đột ngột dễ làm ESP32 reset). PCB đặt in chỉ làm nếu dư thời gian.

---

## 12. 17/11 – Chỉ còn 1 tháng

**Hỏi:** Tôi chỉ còn tầm 1 tháng thôi.

**Trả lời:** Gom kế hoạch còn 5 sprint, mỗi sprint 1 tuần (17/11 → 17/12/2026), cắt bớt phạm vi:
- **Bỏ hẳn:** ESP32 thứ 2, mô hình ngôn ngữ, Telegram/email, PCB đặt in, đổi DHT22.
- **Chỉ làm nếu kịp:** chớp mắt chống ảnh giả, loa phản hồi.
- **Làm đơn giản:** giọng nói bấm nút để nói + luật từ khóa; CSDL SQLite.
- Giữ mọi yêu cầu bắt buộc của đề tài.
- Mỗi sprint khoảng 6,5–7 ngày công trên 7 ngày, gần như làm toàn thời gian. Rủi ro lớn nhất ở phần giao diện và S4. Báo cáo viết rải mỗi tuần. Việc đầu tiên: đặt mua webcam, micro, loa.

---

## 13. 17/11 – Sprint 2 làm như thế nào

**Hỏi:** S2 "Đứng trước camera thì cửa mở, người lạ bị từ chối và cảnh báo" – làm kiểu gì?

**Trả lời:**

```
Webcam → [1] Tìm mặt → [2] Biến mặt thành dãy số → [3] So với người đã đăng ký
   quen + có quyền → publish "MỞ" qua MQTT → ESP32 gọi moCua() → servo
   lạ quá N lần    → chụp ảnh + publish cảnh báo → ghi log
```

Công cụ dễ cài nhất (Python): OpenCV với YuNet (tìm mặt) + SFace (trích đặc trưng), không cần train. *(Sau đó chuyển sang C# – xem mục 14–15; các nguyên tắc dưới vẫn giữ.)*

Kế hoạch 7 ngày: (1) cài đặt, mở webcam, vẽ khung mặt; (2) đăng ký: chụp 10 ảnh, lưu embedding; (3) nhận diện, publish MQTT; (4) ESP32 subscribe và gọi `moCua`; (5) người lạ: chụp ảnh, cảnh báo, ghi log; (6) đo tỷ lệ đúng, FAR/FRR, thời gian; (7) viết chương 3.

CSDL: `nguoi_dung(id, ten, quyen_mo_cua, embedding)` và `log_ra_vao(id, thoi_gian, ten, ket_qua, cach_mo, anh)`.

Ba chi tiết quan trọng:
1. Chờ 3 khung hình liên tiếp cùng ra một người mới mở cửa.
2. Cooldown khoảng 10 giây sau mỗi lần mở.
3. Lệnh MQTT kèm thời điểm gửi `{"cmd":"OPEN","by":"Truong","ts":...}`, ESP32 bỏ lệnh đến trễ.

Chọn ngưỡng bằng thực nghiệm, vẽ FAR/FRR. Lỗi hay gặp: ánh sáng ngược, đứng quá xa (bỏ mặt < ~80 px), load model mỗi khung hình.

---

## 14. 17/11 – Dự án C# chấm công khuôn mặt

**Hỏi:** Tôi đang có dự án C# chấm công bằng khuôn mặt ở app desktop.

**Trả lời:** Hai hướng:
- **A:** Python + website (phải học thêm nhiều trong 1 tháng, rủi ro cao).
- **B (khuyên):** làm tất cả bằng app desktop C#:

| Chức năng | Làm bằng |
|---|---|
| Nhận diện khuôn mặt | Cách làm như dự án chấm công (viết lại) |
| Gửi lệnh ESP32 | MQTTnet |
| Điều khiển từ xa qua Internet | Broker MQTT cloud (HiveMQ Cloud, có TLS); app trên máy khác ngoài mạng nhà |
| Lưu dữ liệu | SQLite |
| Phân quyền | Đăng nhập Admin/Thành viên/Khách trong app |
| Cảnh báo | Popup + âm báo |
| Giọng nói | Whisper.net (tiếng Việt, offline) |

**Lưu ý bản quyền:** code dự án chấm công thuộc về công ty. Không copy code, server, API key hay SDK thương mại; chỉ dùng lại kiến thức; muốn dùng lại code phải xin phép lead; kiểm tra giấy phép thư viện nhận diện.

---

## 15. 17/11 – Chốt app desktop C#

**Hỏi:** Thầy bảo có website hoặc app desktop mà đúng không?

**Trả lời:** Đúng, app desktop C# đáp ứng yêu cầu. **Chốt hướng B.** Excel cập nhật:

| Sprint | Thời gian | Mục tiêu demo |
|---|---|---|
| S1 | 17–23/11 | ESP32 V2.5 chạy MQTT thay Blynk, kết nối broker cloud; khung app C# kết nối MQTT |
| S2 | 24–30/11 | App C#: đứng trước camera thì cửa mở; người lạ bị từ chối, chụp ảnh, cảnh báo, ghi log |
| S3 | 01–07/12 | App C#: đăng nhập, phân quyền, bảng điều khiển, lịch sử, cảnh báo; điều khiển từ máy ngoài mạng |
| S4 | 08–14/12 | Giọng nói (Whisper.net), lớp an toàn lệnh từ xa, PCB đục lỗ + mô hình nhà |
| S5 | 15–17/12 | 10 kịch bản thực nghiệm, báo cáo, slide, video |

Tiến độ tổng tại thời điểm cập nhật: khoảng 18% (nhờ phần kế thừa).

---

## 16. 17/11 – Cho Claude/Codex đọc lại bối cảnh

**Hỏi:** Làm sao để Claude đọc được tất cả lịch sử chat để phân tích + giải pháp, hoặc dùng Codex?

**Trả lời:** Khả năng làm việc nhiều bước nằm sẵn trong Claude. Ba cách để phiên mới nắm bối cảnh:
1. Chat mới trong cùng Project "Truongnd" (bật "Search and reference chats" trong Settings) – tiện nhưng có thể sót chi tiết.
2. File tổng hợp đặt trong Project – chắc chắn nhất. Đã lưu `Tong_hop_do_an_tot_nghiep.md`.
3. Cùng file đặt vào repo: `CLAUDE.md` cho Claude Code, `AGENTS.md` cho Codex.

Lưu ý: file tổng hợp là ảnh chụp tại một thời điểm; chốt thêm gì thì cần cập nhật.

---

## 17. Danh sách file đã tạo

| File | Nội dung | Ở đâu |
|---|---|---|
| Tài liệu "Đồ án tốt nghiệp – Nhà thông minh…" | Kiến trúc, 5 sơ đồ luồng, an toàn, phân quyền, chỉ tiêu, kịch bản (viết theo hướng website, chưa cập nhật sang C#) | Claude Docs |
| `Ke_hoach_Sprint_Do_an_Nha_thong_minh.xlsx` | 3 sheet Tổng quan / Sprint / Backlog, kế hoạch 1 tháng theo hướng C# | Đã gửi trong chat |
| `CLAUDE.md` / `Tong_hop_do_an_tot_nghiep.md` | Tổng hợp mọi quyết định đã chốt | Chat + Project "Truongnd" |
| `Lich_su_trao_doi_do_an.md` | File này | Chat |

---

## 18. Trạng thái hiện tại và việc còn mở

**Đã chốt:** app desktop C#; laptop làm máy AI; MQTT (MQTTnet) thay Blynk, HiveMQ Cloud + Mosquitto; servo + vân tay/PIN dự phòng; model có sẵn, không train; Whisper.net; SQLite; webcam USB; PCB đục lỗ đầu S4; Scrum 5 sprint × 1 tuần.

**Còn mở:**
- Ngày nộp báo cáo và ngày bảo vệ chính xác.
- Thư viện nhận diện cụ thể cho C# (tránh vướng bản quyền công ty).
- Đặt mua webcam, micro, loa.
- Cập nhật tài liệu trên Claude Docs từ hướng website sang app desktop C#.
