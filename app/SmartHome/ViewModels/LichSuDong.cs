namespace SmartHome.ViewModels;

// Dong da dinh dang san de hien tren bang Lich su
public sealed record DongRaVaoHien(string Gio, string Nguoi, string Cach, string KetQua, string DoGiong, string GhiChu, bool DaMo);

public sealed record DongNhatKyHien(
    string Ma, string Gio, string Nguon, string Nguoi, string ThietBi, string Lenh, string KetQua, string Ms, string LyDo, bool Ok,
    string GuiLuc = "", string NhanLuc = "", bool Chan = false);

public sealed record DongCanhBaoHien(int Id, string Loai, string NoiDung, string Gio, bool DaXem)
{
    public bool ChuaXem => !DaXem;

    // Noi dung dang "Tieu de · chi tiet": tach de hien 2 dong
    public string Tieu => NoiDung.Split(" · ", 2)[0];
    public string ChiTiet => NoiDung.Contains(" · ") ? NoiDung.Split(" · ", 2)[1] : "";
}
