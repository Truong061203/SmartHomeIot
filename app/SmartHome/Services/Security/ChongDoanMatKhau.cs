using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Helpers;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Security;

public sealed class ChongDoanMatKhau(
    ILogger<ChongDoanMatKhau> logger, IOptions<CauHinhKhoaMatKhau> cauHinh, TimeProvider? gio = null) : IChongDoanMatKhau
{
    // Doc lai moi lan dung: sua appsettings.json khi app dang chay thi ap dung ngay
    private readonly CauHinhKhoaMatKhau _cauHinh = cauHinh.Value;
    private readonly TimeProvider _gio = gio ?? TimeProvider.System;
    private readonly Dictionary<string, (int SoSai, DateTimeOffset? KhoaDen)> _dem = [];
    private readonly object _khoa = new();

    public int GiayKhoaConLai(string tenDangNhap)
    {
        string ten = Chuan(tenDangNhap);
        lock (_khoa)
        {
            if (!_dem.TryGetValue(ten, out var t) || t.KhoaDen is null) return 0;
            double con = (t.KhoaDen.Value - _gio.GetUtcNow()).TotalSeconds;
            if (con > 0) return (int)Math.Ceiling(con);
            _dem.Remove(ten); // het han khoa: dem lai tu dau
            return 0;
        }
    }

    public void GhiSai(string tenDangNhap)
    {
        int soLanSaiToiDa = _cauHinh.SoLanSaiToiDa, giayKhoa = _cauHinh.GiayKhoa;
        if (soLanSaiToiDa <= 0) return; // 0 = tat khoa
        string ten = Chuan(tenDangNhap);
        int soSai;
        lock (_khoa)
        {
            _dem.TryGetValue(ten, out var t);
            soSai = t.SoSai + 1;
            DateTimeOffset? khoaDen = soSai >= soLanSaiToiDa ? _gio.GetUtcNow().AddSeconds(giayKhoa) : null;
            _dem[ten] = (soSai, khoaDen);
        }

        if (soSai == soLanSaiToiDa)
            logger.LogWarning(SuKienLog.KhoaTamMatKhau,
                "Khóa tạm {TenDangNhap} {Giay} s, vì nhập sai mật khẩu {SoLan} lần liên tiếp", ten, giayKhoa, soSai);
    }

    public void GhiDung(string tenDangNhap)
    {
        lock (_khoa) _dem.Remove(Chuan(tenDangNhap));
    }

    private static string Chuan(string ten) => ten.Trim().ToLowerInvariant();
}
