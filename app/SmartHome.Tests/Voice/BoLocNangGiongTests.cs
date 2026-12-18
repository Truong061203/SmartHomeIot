using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class BoLocNangGiongTests
{
    private static byte[] Pcm(double bienDo, int soKhung)
    {
        var b = new byte[soKhung * 800 * 2];
        for (int i = 0; i < soKhung * 800; i++)
        {
            short v = (short)(Math.Sin(i * 0.2) * bienDo * 32767);
            BitConverter.GetBytes(v).CopyTo(b, i * 2);
        }
        return b;
    }

    [Theory]
    [InlineData(0.04, 0.3)]   // giọng nhỏ được nâng đỉnh lên 0,3
    [InlineData(0.5, 0.5)]    // giọng to giữ nguyên
    public void LayMau_NangGiongNho_KhongHaGiongTo(double vao, double dinhMongDoi)
    {
        var loc = new BoLocGiongNoi();
        loc.Them(Pcm(0.001, 4));
        loc.Them(Pcm(vao, 10));
        var mau = loc.LayMau();
        Assert.NotEmpty(mau);
        Assert.Equal(dinhMongDoi, mau.Max(Math.Abs), 2);
    }

    [Fact]
    public void LayMau_TiengNhoNhuNhieuNen_KhongKichHoat()
    {
        var loc = new BoLocGiongNoi();
        loc.Them(Pcm(0.003, 20));
        Assert.Empty(loc.LayMau());
    }
}
