namespace SmartHome.Models;

// Doc tu muc "NhanDien" trong appsettings.json (CLAUDE.md goc muc 8).
public sealed class CauHinhNhanDien
{
    public double Nguong { get; set; } = 0.45;
    // Nguoi giong nhat phai hon nguoi thu hai it nhat muc nay, khong thi khong chon ai (do lai khi co FAR/FRR)
    public double KhoangCachToiThieu { get; set; } = 0.08;
    public int SoKhungLienTiep { get; set; } = 3;
    // Khong khop ai qua so khung lien tiep nay thi coi la nguoi la, ghi canh bao
    public int SoKhungNguoiLa { get; set; } = 10;
    public int ChoGiay { get; set; } = 10;
    public int MatNhoNhatPx { get; set; } = 80;
    // So luong (thread) ONNX Runtime; doc khi nap model luc mo app
    public int SoLuong { get; set; } = 2;
    // Dang ky anh: mat giong nguoi khac tu muc nay tro len thi chan
    public double NguongTrungAnh { get; set; } = 0.75;
    // Muc chan that su: khong cao hon Nguong, vi giong tu Nguong tro len la nhan dien da coi la mot nguoi
    public double NguongChanTrung => Math.Min(Nguong, NguongTrungAnh);
    // Luu anh mat da can 112x112 dau tien moi lan chay vao data/debug/ de kiem tra can mat (tat khi xong B5)
    public bool LuuAnhCanMat { get; set; }
}
