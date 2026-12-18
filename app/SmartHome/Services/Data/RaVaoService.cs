using Microsoft.EntityFrameworkCore;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Data;

// Bang log_ra_vao va canh_bao. Nguoi la ghi ca hai bang; o "GẦN ĐÂY" chi lay canh bao khac NguoiLa de khong trung dong.
public sealed class RaVaoService(IDbContextFactory<SmartHomeDbContext> dbFactory) : IRaVaoService
{
    private const string NoiDungNguoiLa = "Có người lạ – từ chối";

    public event EventHandler? CoSuKienMoi;
    public event EventHandler? CoNguoiLa;

    public async Task GhiNguoiLaAsync(float doGiong)
    {
        var bayGio = DateTime.Now;
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            db.CanhBao.Add(new CanhBao { ThoiGian = bayGio, Loai = LoaiCanhBao.NguoiLa, NoiDung = NoiDungNguoiLa });
            db.LogRaVao.Add(new LogRaVao
            {
                ThoiGian = bayGio,
                CachMo = CachMo.Face,
                KetQua = KetQuaRaVao.TuChoi,
                DoGiong = doGiong,
            });
            await db.SaveChangesAsync();
        }
        CoSuKienMoi?.Invoke(this, EventArgs.Empty);
        CoNguoiLa?.Invoke(this, EventArgs.Empty);
    }

    public async Task GhiAsync(LogRaVao dong)
    {
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            db.LogRaVao.Add(dong);
            await db.SaveChangesAsync();
        }
        CoSuKienMoi?.Invoke(this, EventArgs.Empty);
    }

    public async Task GhiCanhBaoAsync(CanhBao canhBao)
    {
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            db.CanhBao.Add(canhBao);
            await db.SaveChangesAsync();
        }
        CoSuKienMoi?.Invoke(this, EventArgs.Empty);
    }

    public async Task<IReadOnlyList<SuKienGanDay>> GanDayAsync(int soDong)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var raVao = await db.LogRaVao.OrderByDescending(l => l.ThoiGian).Take(soDong).ToListAsync();
        var canhBao = await db.CanhBao.Where(c => c.Loai != LoaiCanhBao.NguoiLa)
            .OrderByDescending(c => c.ThoiGian).Take(soDong).ToListAsync();
        return raVao.Select(l => new SuKienGanDay(NoiDung(l), l.ThoiGian))
            .Concat(canhBao.Select(c => new SuKienGanDay(c.NoiDung, c.ThoiGian)))
            .OrderByDescending(s => s.ThoiGian)
            .Take(soDong)
            .ToList();
    }

    private static string NoiDung(LogRaVao l) => (l.KetQua, l.NguoiDungId) switch
    {
        (KetQuaRaVao.TuChoi, null) => NoiDungNguoiLa,
        (KetQuaRaVao.TuChoi, _) => "Từ chối mở cửa",
        _ => l.CachMo switch
        {
            CachMo.Face => "Cửa đã mở bằng nhận diện",
            CachMo.Fingerprint => "Cửa đã mở bằng vân tay",
            CachMo.Pin => "Cửa đã mở bằng PIN",
            CachMo.App => "Cửa đã mở từ app",
            _ => "Cửa đã mở từ xa",
        },
    };
}
