using Microsoft.EntityFrameworkCore;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Data;

public sealed class NhatKyLenhService(IDbContextFactory<SmartHomeDbContext> dbFactory) : INhatKyLenhService
{
    public async Task GhiAsync(NhatKyLenh dong)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        db.NhatKyLenh.Add(dong);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<LenhCuoi>> LenhCuoiThietBiAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var moi = await db.NhatKyLenh
            .Where(l => l.ThietBi != ThietBi.Cua && l.KetQua == KetQuaLenh.Ok)
            .OrderByDescending(l => l.ThoiGianGui)
            .Take(200)
            .GroupJoin(db.NguoiDung, l => l.NguoiDungId, n => n.Id, (l, n) => new { l, n })
            .SelectMany(x => x.n.DefaultIfEmpty(), (x, n) => new { x.l.ThietBi, x.l.Lenh, x.l.ThoiGianGui, x.l.Nguon, Ten = n == null ? null : n.TenDangNhap })
            .ToListAsync();
        return moi.GroupBy(d => d.ThietBi).Select(g => g.First())
            .Select(d => new LenhCuoi(d.ThietBi, d.Lenh, d.ThoiGianGui, d.Ten, d.Nguon)).ToList();
    }

    public async Task<IReadOnlyList<LanMoCua>> MoCuaGanDayAsync(int soLuong)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var ds = await db.NhatKyLenh
            .Where(l => l.ThietBi == ThietBi.Cua && l.Lenh == "OPEN" && l.KetQua == KetQuaLenh.Ok)
            .OrderByDescending(l => l.ThoiGianGui)
            .Take(soLuong)
            .GroupJoin(db.NguoiDung, l => l.NguoiDungId, n => n.Id, (l, n) => new { l, n })
            .SelectMany(x => x.n.DefaultIfEmpty(), (x, n) => new { x.l.Nguon, x.l.ThoiGianGui, Ten = n == null ? null : n.TenDangNhap })
            .ToListAsync();
        return ds.Select(d => new LanMoCua(d.Ten, d.Nguon, d.ThoiGianGui)).ToList();
    }
}
