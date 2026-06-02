# Dự án ESP32 Smart Home

File chính để phát triển và nạp code:

`Production/Production.ino`

## Cấu hình Blynk và WiFi

Thông tin Blynk và WiFi đang được đặt trực tiếp trong `Production/Production.ino` để mở bằng Arduino IDE là có thể nạp ngay, không cần thêm file `secrets.h`.

Nếu đưa dự án lên GitHub hoặc chia sẻ công khai, nên đổi lại Blynk token, mật khẩu WiFi và các thông tin nhạy cảm trước khi chia sẻ.

## Cấu trúc thư mục

- `Production/`: bản chính đang dùng để phát triển. Xem `Production/README.md` để biết chức năng đang xử lý và cách test từng phần.
- `Archive/`: các bản cũ giữ lại để đối chiếu khi cần. Xem thêm `Archive/README.md` để biết từng file có chức năng gì.
- `.gitignore`: bỏ qua file build và file tạm của hệ thống.

## Các bản trong Archive

- `Admin_BaoDong_NoEmail_V2_5.ino`: bản đầy đủ nhất trước khi tách ra làm bản chính, có Admin Menu và báo động qua Blynk.
- `Admin_ThongBao_NoEmail_V2_4.ino`: bản admin cũ hơn, còn dùng thêm trạng thái thông báo trên Blynk.
- `TiengViet_Blynk_5s_V2_3.ino`: bản tiếng Việt, gửi dữ liệu Blynk theo chu kỳ 5 giây.
- `GasState_Blynk_NoEmail_V2_1.ino`: bản tập trung vào trạng thái khí gas và Blynk, không dùng email.
- `Blynk_NoEmail_CoBan_V2.ino`: bản Blynk cơ bản, chưa có các chức năng admin nâng cao.
- `Refactor_BatTatModule_V3.ino`: bản thử nghiệm refactor, có công tắc bật/tắt module để test.
- `Email_BaoDong_V3_CoSecret.ino`: bản có cảnh báo email, đang chứa thông tin nhạy cảm cũ nên không nên commit hoặc chia sẻ.

## Ghi chú làm việc với Git

Bản chính đã được Git theo dõi. Thư mục `Archive/` hiện giữ để tham khảo; chỉ nên commit thư mục này sau khi đã xóa hoặc thay thế toàn bộ token, mật khẩu WiFi và mật khẩu email cũ.
