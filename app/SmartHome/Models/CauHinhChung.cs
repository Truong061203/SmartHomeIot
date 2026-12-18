namespace SmartHome.Models;

// Cac muc le trong appsettings.json khong thuoc nhom nao (BoQuaDangNhap, DuLieu, DieuPhoi, Serilog)
public sealed class CauHinhChung
{
    // Chi doc luc mo app
    public bool BoQuaDangNhap { get; set; }
    // Chi doc luc mo app; duong dan tuong doi tinh tu thu muc exe
    public string ThuMucGoc { get; set; } = "data";
    public bool CheDoMock { get; set; }
    // Ten muc Serilog: Verbose, Debug, Information, Warning, Error, Fatal
    public string MucLog { get; set; } = "Information";
}
