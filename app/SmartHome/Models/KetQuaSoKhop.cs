namespace SmartHome.Models;

// Vi sao du nguong ma khong chon ai. SatNguoiKhac: hai nguoi diem sat nhau.
// TrungHoSo: nguoi giong nhat dang bi ngung nhan dien vi trung mat voi tai khoan khac.
public enum LyDoKhongChon { Khong, SatNguoiKhac, TrungHoSo }

// Nguoi giong nhat va do giong (cosine, -1..1). Khop = do giong >= nguong va khong co LyDo.
public sealed record KetQuaSoKhop(int? NguoiDungId, string? TenDangNhap, float DoGiong, bool Khop)
{
    public string? HoTen { get; init; }
    public bool DuocMoCua { get; init; }
    public LyDoKhongChon LyDo { get; init; }
}
