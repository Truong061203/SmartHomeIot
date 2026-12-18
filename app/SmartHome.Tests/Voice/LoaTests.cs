using Microsoft.Extensions.Logging.Abstractions;
using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class LoaTests
{
    [Fact]
    public void TatCaDoanDeuDocDuoc()
    {
        var ten = ("bat_quat tat_quat bat_khach tat_khach bat_ngu tat_ngu bat_hanh_lang tat_hanh_lang " +
            "bat_den tat_den bat_nhom tat_nhom mot_phan mat_ket_noi quyen khoa_quat cua khong_ro khong_hieu " +
            "hoi_trang_thai chua_ho_tro trang_thai_bat trang_thai_tat chua_ro_trang_thai da_huy hoi_khach hoi_ngu hoi_hanh_lang hoi_quat hoi_den hoi_bat hoi_tat " +
            "phong nhieu loi mic model thieu cu gas_an_toan gas_canh_bao gas_thong_gio xem nhiet am do phan_tram am_so mot lam")
            .Split(' ').Concat(Enumerable.Range(0, 101).Where(n => n < 20 || n % 10 == 0).Select(n => $"so_{n}"));
        foreach (string key in ten)
        {
            using var am = LoaService.Ghep([key]);
            Assert.True(am.Length > 4800, key);
            Assert.True(am.ToArray().Any(b => b != 0), key);
        }
    }

    [Fact]
    public void ChonDungCau()
    {
        Assert.Equal("bat_quat", CauDoc.DieuKhien(true, [ThietBi.Quat]));
        Assert.Equal("tat_nhom", CauDoc.DieuKhien(false, [ThietBi.DenPhongNgu, ThietBi.Quat]));
        Assert.Equal("bat_den", CauDoc.DieuKhien(true, [ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang]));
        var mt = new MoiTruong(-2.5, 67.8, 23, "THONG_GIO", DateTime.Now);
        Assert.Equal(new[] { "nhiet", "am_so", "so_3", "do" }, CauDoc.CamBien(CamBienHoi.NhietDo, mt, true));
        Assert.Equal(new[] { "cu", "am", "so_60", "so_8", "phan_tram" }, CauDoc.CamBien(CamBienHoi.DoAm, mt, false));
        Assert.Equal(new[] { "gas_thong_gio" }, CauDoc.CamBien(CamBienHoi.Gas, mt, true));
        Assert.Equal(new[] { "thieu" }, CauDoc.CamBien(CamBienHoi.Gas, null, true));
        Assert.Equal(new[] { "xem" }, CauDoc.CamBien(CamBienHoi.DoAm, mt with { DoAm = double.NaN }, true));
    }

    [Theory]
    [InlineData(21, "so_20", "mot")]
    [InlineData(35, "so_30", "lam")]
    [InlineData(99, "so_90", "so_9")]
    public void DocHangChuc(int n, string chuc, string le)
    {
        var mt = new MoiTruong(n, 0, 0, "", DateTime.Now);
        Assert.Equal(new[] { "nhiet", chuc, le, "do" }, CauDoc.CamBien(CamBienHoi.NhietDo, mt, true));
    }

    [Fact]
    public async Task ThieuTepVaHuyKhongLamLoiLenh()
    {
        var loa = new LoaService(NullLogger<LoaService>.Instance);
        await loa.PhatAsync(["tep_khong_ton_tai"], CancellationToken.None);
        await loa.PhatAsync(["bat_quat"], new CancellationToken(true));
        Assert.Throws<InvalidDataException>(() => LoaService.Ghep(["../warmup"]));
    }
}
