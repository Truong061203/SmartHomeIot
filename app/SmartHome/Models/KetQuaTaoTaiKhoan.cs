namespace SmartHome.Models;

public enum LoiTaiKhoan { TenKhongHopLe, TrungTen, MatKhauNgan, ThieuHoTen }

// Id co gia tri khi tao duoc; Loi co gia tri khi bi tu choi
public sealed record KetQuaTaoTaiKhoan(int? Id, LoiTaiKhoan? Loi)
{
    public bool ThanhCong => Loi is null;

    public static KetQuaTaoTaiKhoan Tao(int id) => new(id, null);
    public static KetQuaTaoTaiKhoan TuChoi(LoiTaiKhoan loi) => new(null, loi);
}
