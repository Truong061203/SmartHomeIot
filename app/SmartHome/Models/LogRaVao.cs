namespace SmartHome.Models;

public enum CachMo { Face, Fingerprint, Pin, App, Remote }

public enum KetQuaRaVao { Mo, TuChoi }

// Bang log_ra_vao. NguoiDungId null = nguoi la.
public class LogRaVao
{
    public int Id { get; set; }
    public DateTime ThoiGian { get; set; }
    public int? NguoiDungId { get; set; }
    public CachMo CachMo { get; set; }
    public KetQuaRaVao KetQua { get; set; }
    public double? DoGiong { get; set; }
    public string? Anh { get; set; }
}
