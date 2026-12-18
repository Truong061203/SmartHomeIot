using Microsoft.EntityFrameworkCore;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Data;

public sealed class LichSuService(IDbContextFactory<SmartHomeDbContext> dbFactory) : ILichSuService
{
    private const int ToiDa = 500;

    public async Task<IReadOnlyList<DongRaVao>> RaVaoAsync(BoLocLichSu loc)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var ds = await db.LogRaVao
            .Where(l => l.ThoiGian >= loc.Tu && l.ThoiGian < loc.Den && (loc.NguoiDungId == null || l.NguoiDungId == loc.NguoiDungId))
            .OrderByDescending(l => l.ThoiGian).Take(ToiDa)
            .GroupJoin(db.NguoiDung, l => l.NguoiDungId, n => n.Id, (l, n) => new { l, n })
            .SelectMany(x => x.n.DefaultIfEmpty(), (x, n) => new { x.l, Ten = n == null ? null : n.TenDangNhap })
            .ToListAsync();
        return ds.Select(d => new DongRaVao(
            d.l.ThoiGian, d.Ten ?? (d.l.NguoiDungId == null && d.l.CachMo == CachMo.Face ? "Người lạ" : "Không rõ"),
            d.l.CachMo, d.l.KetQua, d.l.DoGiong, d.l.NguoiDungId == null && d.l.CachMo == CachMo.Face)).ToList();
    }

    public async Task<IReadOnlyList<DongNhatKy>> NhatKyAsync(BoLocLichSu loc)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var ds = await db.NhatKyLenh
            .Where(l => l.ThoiGianGui >= loc.Tu && l.ThoiGianGui < loc.Den && (loc.NguoiDungId == null || l.NguoiDungId == loc.NguoiDungId))
            .OrderByDescending(l => l.ThoiGianGui).Take(ToiDa)
            .GroupJoin(db.NguoiDung, l => l.NguoiDungId, n => n.Id, (l, n) => new { l, n })
            .SelectMany(x => x.n.DefaultIfEmpty(), (x, n) => new { x.l, Ten = n == null ? null : n.TenDangNhap })
            .ToListAsync();
        return ds.Select(d => new DongNhatKy(
            d.l.MaLenh, d.l.ThoiGianGui, d.l.Nguon, d.Ten ?? "—", d.l.ThietBi, d.l.Lenh, d.l.KetQua, d.l.ThoiGianMs, d.l.LyDo, d.l.ThoiGianPhanHoi)).ToList();
    }

    public async Task<IReadOnlyList<CanhBao>> CanhBaoAsync(BoLocLichSu loc, IReadOnlyList<LoaiCanhBao> loaiThay)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.CanhBao.AsNoTracking()
            .Where(c => c.ThoiGian >= loc.Tu && c.ThoiGian < loc.Den && loaiThay.Contains(c.Loai))
            .OrderByDescending(c => c.ThoiGian).Take(ToiDa).ToListAsync();
    }

    public async Task<IReadOnlyList<NguoiLoc>> NguoiAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var ten = await db.NguoiDung.OrderBy(n => n.TenDangNhap).Select(n => new NguoiLoc(n.Id, n.TenDangNhap)).ToListAsync();
        return [new NguoiLoc(null, "Tất cả"), .. ten];
    }

    public async Task DanhDauDaXemAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.CanhBao.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.DaXem, true));
    }

    public async Task DanhDauTatCaDaXemAsync(IReadOnlyList<LoaiCanhBao> loaiThay)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.CanhBao.Where(c => !c.DaXem && loaiThay.Contains(c.Loai))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DaXem, true));
    }
}
