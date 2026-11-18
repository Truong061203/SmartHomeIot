# Tài liệu dự án

Đề bài, nền tảng kế thừa và hướng phát triển nằm tại [PROJECT_CONTEXT.md](../PROJECT_CONTEXT.md). Cây thư mục tổng thể nằm tại [README chính](../README.md#cấu-trúc-thư-mục-dự-án).

## Vị trí lưu tài liệu

| Thư mục | Nội dung |
| --- | --- |
| `course-project/` | Tài liệu kế thừa từ đồ án cơ sở ngành |

Hiện chỉ có tài liệu đồ án cơ sở ngành. Báo cáo tốt nghiệp, kịch bản thực nghiệm, slide và datasheet sẽ được bổ sung khi có file thực tế; lúc đó mới tạo thư mục tương ứng.

## Tài liệu kế thừa

- [Báo cáo đồ án cơ sở ngành](course-project/report.docx), tên cũ: `BaoCao_DoAn_CoSoNganh.docx`.
- [Bản nháp sơ đồ khối và phân tích hệ thống](course-project/system-analysis-draft.docx), tên cũ: `Nhap_SoDoKhoi_PhanTichHeThong.docx`.

Hai file Word được đổi tên và di chuyển, giữ nguyên nội dung. Đây là tài liệu tham khảo của đồ án cũ; cần đối chiếu với firmware hiện tại khi sử dụng.

## Quy ước tổ chức file

- Tên thư mục và file mới dùng tiếng Anh, chữ thường, không dấu, không khoảng trắng; phân cách từ bằng dấu gạch ngang, ví dụ `gas-alarm-test.csv`.
- Giữ tên thông dụng như `README.md`, `PROJECT_CONTEXT.md` và tên file do công cụ yêu cầu.
- Với Arduino, giữ tên thư mục sketch trùng tên file `.ino` chính: `SmartHome_ESP32/SmartHome_ESP32.ino`.
- Mã nguồn ESP32 nằm trong `firmware/`; tài liệu nằm trong `docs/`.
- Chỉ tạo thêm thư mục khi có nội dung thực tế. Phần AI, web và phần cứng sẽ được tổ chức khi bắt đầu triển khai; chưa tạo thư mục trống hoặc file `.gitkeep`.
- File sinh ra khi build, thư viện tải về, môi trường chạy và cấu hình bí mật được loại trừ bằng `.gitignore`.
