namespace SmartHome.Models;

// Bang cam_bien: luu 1 ban moi phut tu home/moitruong
public class CamBien
{
    public int Id { get; set; }
    public DateTime ThoiGian { get; set; }
    public double NhietDo { get; set; }
    public double DoAm { get; set; }
    public int Gas { get; set; }
    public string TrangThaiGas { get; set; } = "";
}
