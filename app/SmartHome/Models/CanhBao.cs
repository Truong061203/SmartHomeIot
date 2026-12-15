namespace SmartHome.Models;

public enum LoaiCanhBao { Gas, DotNhap, NguoiLa, Offline }

// Bang canh_bao
public class CanhBao
{
    public int Id { get; set; }
    public DateTime ThoiGian { get; set; }
    public LoaiCanhBao Loai { get; set; }
    public string NoiDung { get; set; } = "";
    public string? Anh { get; set; }
    public bool DaXem { get; set; }
}
