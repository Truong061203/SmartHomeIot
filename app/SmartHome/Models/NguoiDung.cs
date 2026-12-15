namespace SmartHome.Models;

public enum VaiTro { Admin, ThanhVien, Khach }

// Bang nguoi_dung. TenDangNhap chi gom a-z, 0-9, _ (3-24 ky tu), khong doi sau khi tao.
public class NguoiDung
{
    public int Id { get; set; }
    public string TenDangNhap { get; set; } = "";
    // Dang pbkdf2$<vong>$<salt b64>$<hash b64>
    public string MatKhauBam { get; set; } = "";
    public string HoTen { get; set; } = "";
    public VaiTro VaiTro { get; set; }
    public bool DuocMoCua { get; set; }
    public bool DangHoatDong { get; set; } = true;
    public DateTime NgayTao { get; set; }
}
