using SmartHome.Services.Security;

namespace SmartHome.Tests.Security;

public class BamMatKhauTests
{
    [Fact]
    public void Bam_RoiKiem_DungVaSai()
    {
        string bam = BamMatKhau.Bam("matkhau123");
        Assert.True(BamMatKhau.Dung("matkhau123", bam));
        Assert.False(BamMatKhau.Dung("matkhau124", bam));
    }

    [Fact]
    public void HaiLanBam_RaChuoiKhacNhau()
    {
        Assert.NotEqual(BamMatKhau.Bam("abcdef"), BamMatKhau.Bam("abcdef"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("pbkdf2$x$y$z")]
    [InlineData("pbkdf2$1000$khong-phai-b64$@@")]
    public void ChuoiBamHong_TraFalse(string chuoiBam)
    {
        Assert.False(BamMatKhau.Dung("abcdef", chuoiBam));
    }
}
