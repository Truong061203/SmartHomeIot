namespace SmartHome.Models;

// Tham so Admin chinh o man Cai dat (luu trong data/settings.json). Ghi de len appsettings.json khi mo app.
public sealed class ThamSoHeThong
{
    public double Nguong { get; set; } = 0.45;
    public int SoKhungLienTiep { get; set; } = 3;
    public int MatNhoNhatPx { get; set; } = 80;
    public int SoLuong { get; set; } = 2;
    public int FpsNhanDien { get; set; } = 10;
    public int NghiGiay { get; set; } = 10;
    public double ChanTrung { get; set; } = 0.75;
    public int HanLenhGiay { get; set; } = 10;

    public ThamSoHeThong Sao() => (ThamSoHeThong)MemberwiseClone();

    // Gia tri hien dang chay (appsettings + ghi de) de man Cai dat hien dung so thuc te
    public static ThamSoHeThong TuCauHinh(CauHinhNhanDien nd, CauHinhCamera cam) => new()
    {
        Nguong = nd.Nguong,
        SoKhungLienTiep = nd.SoKhungLienTiep,
        MatNhoNhatPx = nd.MatNhoNhatPx,
        NghiGiay = nd.ChoGiay,
        SoLuong = nd.SoLuong,
        ChanTrung = nd.NguongTrungAnh,
        FpsNhanDien = (int)Math.Round(cam.FpsNhanDien),
    };

    // Chep cac gia tri app dang dung that sang cau hinh dang chay
    public void ApDung(CauHinhNhanDien nd, CauHinhCamera cam)
    {
        nd.Nguong = Nguong;
        nd.SoKhungLienTiep = SoKhungLienTiep;
        nd.MatNhoNhatPx = MatNhoNhatPx;
        nd.ChoGiay = NghiGiay;
        nd.SoLuong = SoLuong;
        nd.NguongTrungAnh = ChanTrung;
        cam.FpsNhanDien = FpsNhanDien;
    }
}
