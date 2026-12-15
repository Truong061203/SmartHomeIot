namespace SmartHome.Models;

// Doc tu muc "KhoaMatKhau" trong appsettings.json. Nhap sai mat khau lien tiep thi khoa tam tai khoan o app.
public sealed class CauHinhKhoaMatKhau
{
    // So lan sai lien tiep thi khoa; 0 = tat khoa (tien khi demo)
    public int SoLanSaiToiDa { get; set; } = 5;
    public int GiayKhoa { get; set; } = 60;
}
