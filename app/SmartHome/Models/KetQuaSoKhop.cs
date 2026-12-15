namespace SmartHome.Models;

// Nguoi giong nhat va do giong (cosine, -1..1). Khop = do giong >= nguong.
public sealed record KetQuaSoKhop(int? NguoiDungId, string? TenDangNhap, float DoGiong, bool Khop)
{
    public string? HoTen { get; init; }
    public bool DuocMoCua { get; init; }
}
