namespace SmartHome.Services.Interfaces;

// Dem so lan nhap sai mat khau theo ten dang nhap, dung chung cho Dang nhap va hop mo cua tren app.
// Sai lien tiep 5 lan thi khoa 60 giay; dung mat khau thi dem lai tu dau. Chi giu trong bo nho.
public interface IChongDoanMatKhau
{
    // 0 neu chua bi khoa
    int GiayKhoaConLai(string tenDangNhap);
    void GhiSai(string tenDangNhap);
    void GhiDung(string tenDangNhap);
}
