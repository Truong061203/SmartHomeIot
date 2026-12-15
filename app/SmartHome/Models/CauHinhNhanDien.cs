namespace SmartHome.Models;

// Doc tu muc "NhanDien" trong appsettings.json (CLAUDE.md goc muc 8).
public sealed class CauHinhNhanDien
{
    public double Nguong { get; set; } = 0.45;
    public int SoKhungLienTiep { get; set; } = 3;
    // Khong khop ai qua so khung lien tiep nay thi coi la nguoi la, ghi canh bao
    public int SoKhungNguoiLa { get; set; } = 10;
    public int ChoGiay { get; set; } = 10;
    public int MatNhoNhatPx { get; set; } = 80;
    // So luong (thread) ONNX Runtime; doc khi nap model luc mo app
    public int SoLuong { get; set; } = 2;
    // Dang ky anh: mat giong nguoi khac tu muc nay tro len thi chan
    public double NguongTrungAnh { get; set; } = 0.75;
    // Luu anh mat da can 112x112 dau tien moi lan chay vao data/debug/ de kiem tra can mat (tat khi xong B5)
    public bool LuuAnhCanMat { get; set; }
}
