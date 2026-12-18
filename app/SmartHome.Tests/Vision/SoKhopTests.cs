using SmartHome.Models;
using SmartHome.Services.Vision;

namespace SmartHome.Tests.Vision;

public class SoKhopTests
{
    private static MauKhuonMat Mau(int id, params float[] e) => new(id, $"nguoi{id}", true, e);

    private static KetQuaSoKhop Chon(float[] e, MauKhuonMat[] mau, double nguong, params int[] idTrung) =>
        SoKhop.ChonNguoi(e, mau, idTrung.ToDictionary(id => id, _ => mau[0]),
            new CauHinhNhanDien { Nguong = nguong, KhoangCachToiThieu = 0.08 });

    [Fact]
    public void DoGiong_VoiChinhNo_Bang1()
    {
        float[] v = [0.3f, -0.4f, 0.5f];
        Assert.Equal(1f, SoKhop.DoGiong(v, v), 5);
    }

    [Fact]
    public void DoGiong_HaiVectorTrucGiao_Bang0()
    {
        Assert.Equal(0f, SoKhop.DoGiong([1, 0], [0, 1]), 5);
    }

    [Fact]
    public void DoGiong_KhacDoDai_NemLoi()
    {
        Assert.Throws<ArgumentException>(() => SoKhop.DoGiong([1, 0], [1, 0, 0]));
    }

    [Fact]
    public void ChuanHoaL2_RaDoDai1()
    {
        float[] v = [3, 4];
        SoKhop.ChuanHoaL2(v);
        Assert.Equal(0.6f, v[0], 5);
        Assert.Equal(0.8f, v[1], 5);
    }

    [Fact]
    public void ChonNguoi_LayMauCaoNhatTrenNhieuAnh()
    {
        var mau = new[] { Mau(1, 0, 1), Mau(2, 0.6f, 0.8f), Mau(2, 1, 0) };
        var kq = Chon([1, 0], mau, 0.5);
        Assert.Equal(2, kq.NguoiDungId);
        Assert.Equal(1f, kq.DoGiong, 5);
        Assert.True(kq.Khop);
    }

    [Fact]
    public void ChonNguoi_DuoiNguong_KhongKhop()
    {
        var kq = Chon([1, 0], [Mau(1, 0.6f, 0.8f)], 0.7);
        Assert.Equal(1, kq.NguoiDungId);
        Assert.False(kq.Khop);
    }

    [Fact]
    public void ChonNguoi_KhongCoMau_KhongCoNguoi()
    {
        var kq = Chon([1, 0], [], 0.5);
        Assert.Null(kq.NguoiDungId);
        Assert.False(kq.Khop);
    }

    [Fact]
    public void ChonNguoi_HaiNguoiSatDiem_KhongChonAi()
    {
        // Diem 1.00 va 0.96
        var kq = Chon([1, 0], [Mau(1, 1, 0), Mau(2, 0.96f, 0.28f)], 0.5);
        Assert.False(kq.Khop);
        Assert.Equal(LyDoKhongChon.SatNguoiKhac, kq.LyDo);
    }

    [Fact]
    public void ChonNguoi_HaiAnhCuaMotNguoiSatDiem_VanKhop()
    {
        var kq = Chon([1, 0], [Mau(1, 1, 0), Mau(1, 0.96f, 0.28f), Mau(2, 0.8f, 0.6f)], 0.5);
        Assert.True(kq.Khop);
        Assert.Equal(LyDoKhongChon.Khong, kq.LyDo);
    }

    [Fact]
    public void ChonNguoi_SatDiemNhungDuoiNguong_LaNguoiLa()
    {
        var kq = Chon([1, 0], [Mau(1, 0.28f, 0.96f), Mau(2, 0.28f, -0.96f)], 0.5);
        Assert.False(kq.Khop);
        Assert.Equal(LyDoKhongChon.Khong, kq.LyDo);
    }

    [Fact]
    public void ChonNguoi_MatDangBiTrung_KhongKhop_KhongPhaiNguoiLa()
    {
        var kq = Chon([1, 0], [Mau(1, 1, 0), Mau(2, 0.8f, 0.6f)], 0.5, 1, 2);
        Assert.False(kq.Khop);
        Assert.Equal(LyDoKhongChon.TrungHoSo, kq.LyDo);
    }

    [Fact]
    public void ChonNguoi_NguoiKhacKhongBiTrung_VanKhop()
    {
        var kq = Chon([0, 1], [Mau(1, 1, 0), Mau(2, 0.96f, 0.28f), Mau(3, 0, 1)], 0.5, 1, 2);
        Assert.True(kq.Khop);
        Assert.Equal(3, kq.NguoiDungId);
    }

    // Do giong cua hai mau la 0.68: duoi muc chan cu 0.75 nhung tren nguong nhan dien 0.50
    private static readonly float[] GanGiong = [0.68f, 0.7332f];

    [Fact]
    public void NguongChanTrung_KhongCaoHonNguongNhanDien()
    {
        Assert.Equal(0.5, new CauHinhNhanDien { Nguong = 0.5, NguongTrungAnh = 0.75 }.NguongChanTrung);
        Assert.Equal(0.6, new CauHinhNhanDien { Nguong = 0.7, NguongTrungAnh = 0.6 }.NguongChanTrung);
    }

    [Fact]
    public void TimTrung_GiongTrenNguongNhanDien_BiChan()
    {
        double nguong = new CauHinhNhanDien { Nguong = 0.5, NguongTrungAnh = 0.75 }.NguongChanTrung;
        Assert.Equal(1, SoKhop.TimTrung(GanGiong, [Mau(1, 1, 0)], 2, nguong)?.NguoiDungId);
        Assert.Null(SoKhop.TimTrung(GanGiong, [Mau(1, 1, 0)], 1, nguong));
    }

    [Fact]
    public void TimCacNguoiTrung_TraCaHaiNguoi_KhongTinhNguoiKhac()
    {
        var trung = SoKhop.TimCacNguoiTrung([Mau(1, 1, 0), Mau(2, GanGiong), Mau(3, -1, 0)], 0.5);
        Assert.Equal([1, 2], trung.Keys.Order());
        Assert.Equal(2, trung[1].NguoiDungId);
        Assert.Equal(1, trung[2].NguoiDungId);
    }

    [Fact]
    public void TimCacNguoiTrung_NhieuAnhCuaCungMotNguoi_KhongPhaiTrung()
    {
        Assert.Empty(SoKhop.TimCacNguoiTrung([Mau(1, 1, 0), Mau(1, 1, 0)], 0.5));
    }
}
