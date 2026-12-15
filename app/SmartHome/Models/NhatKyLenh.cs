namespace SmartHome.Models;

public enum NguonLenh { Face, Voice, Button, Remote }

public enum ThietBi { DenPhongKhach, DenPhongNgu, DenHanhLang, Quat, Cua }

public enum KetQuaLenh { Ok, Chan, Loi, KhongPhanHoi }

// Bang nhat_ky_lenh: moi lenh thiet bi qua bo dieu phoi. ThoiGianMs = phan hoi - gui, so lieu cho bao cao.
public class NhatKyLenh
{
    public int Id { get; set; }
    public string MaLenh { get; set; } = "";
    public DateTime ThoiGianGui { get; set; }
    public DateTime? ThoiGianPhanHoi { get; set; }
    public int? ThoiGianMs { get; set; }
    public int? NguoiDungId { get; set; }
    public NguonLenh Nguon { get; set; }
    public ThietBi ThietBi { get; set; }
    // ON / OFF / OPEN
    public string Lenh { get; set; } = "";
    public KetQuaLenh KetQua { get; set; }
    public string? LyDo { get; set; }
}
