using System.Globalization;
using SmartHome.Helpers;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Mot dong the Canh bao o man Tong quan va noi dung hop Chi tiet canh bao (TQ21)
public sealed class CanhBaoTongQuan
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public CanhBaoTongQuan(CanhBao c)
    {
        Id = c.Id;
        Loai = NhanLichSu.Loai(c.Loai);
        Mau = c.Loai switch { LoaiCanhBao.NguoiLa or LoaiCanhBao.DotNhap => "do", LoaiCanhBao.Gas => "vang", _ => "xam" };
        string[] phan = c.NoiDung.Split(" · ", 2);
        Tieu = phan[0];
        string gio = c.ThoiGian.ToString("HH:mm", Vi);
        Phu = phan.Length > 1 ? phan[1] + " · " + gio : gio;
        Moi = !c.DaXem;
        NguoiLa = c.Loai == LoaiCanhBao.NguoiLa;
        ThoiDiem = c.ThoiGian.ToString("HH:mm:ss · dd/MM/yyyy", Vi);
        ChiTiet = c.NoiDung;
    }

    public int Id { get; }
    public string Loai { get; }
    public string Mau { get; }
    public string Tieu { get; }
    public string Phu { get; }
    public bool Moi { get; }
    public bool NguoiLa { get; }
    public string ThoiDiem { get; }
    public string ChiTiet { get; }
}
