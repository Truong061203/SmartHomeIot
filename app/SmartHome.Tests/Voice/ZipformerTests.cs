using Microsoft.Extensions.Logging.Abstractions;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class ZipformerTests
{
    [Theory]
    [InlineData("Ừ", null)]
    [InlineData(" ờ ", null)]
    [InlineData("<", null)]
    [InlineData(" BẬT QUẠT ", "bật quạt")]
    [InlineData("ĐỪNG BẬT QUẠT", "đừng bật quạt")]
    public void LocKetQua(string cau, string? mongDoi) => Assert.Equal(mongDoi, ZipformerService.LocVanBan(cau));

    [Fact]
    public async Task ThieuModel_BaoLoiRoRang_ChoMauRongVaHuyKhongNap()
    {
        await using var zip = new ZipformerService(NullLogger<ZipformerService>.Instance,
            Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString()));
        Assert.False(zip.CoModel);
        Assert.Null(await zip.ChuyenThanhChuAsync([]));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            zip.ChuyenThanhChuAsync([1], new CancellationToken(true)));
        await Assert.ThrowsAsync<FileNotFoundException>(() => zip.ChuyenThanhChuAsync([1]));
    }

    [Fact]
    public async Task DisposeAsync_GoiHaiLanKhongNemLoi()
    {
        var zip = new ZipformerService(NullLogger<ZipformerService>.Instance,
            Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString()));
        await zip.DisposeAsync();
        await zip.DisposeAsync();
    }

    [Fact]
    public void RuntimeX64ChungVoiKhuonMat()
    {
        var root = AppContext.BaseDirectory;
        Assert.True(File.Exists(Path.Combine(root, "sherpa-onnx-c-api.dll")));
        Assert.True(File.Exists(Path.Combine(root, "sherpa-onnx.dll")));
        var runtime = Path.Combine(root, "runtimes", "win-x64", "native", "onnxruntime.dll");
        if (!File.Exists(runtime)) runtime = Path.Combine(root, "onnxruntime.dll");
        var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(runtime);
        Assert.Equal(1, version.FileMajorPart);
        Assert.True(version.FileMinorPart >= 32, version.FileVersion);
    }
}
