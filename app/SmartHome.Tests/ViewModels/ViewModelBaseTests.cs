using SmartHome.ViewModels.Base;

namespace SmartHome.Tests.ViewModels;

public class ViewModelBaseTests
{
    private sealed class ViewModelThu : ViewModelBase
    {
        public Task Chay(Func<Task> tacVu) => ChayAsync(tacVu);
    }

    [Fact]
    public async Task ChayAsync_ThanhCong_TatDangBanVaKhongCoLoi()
    {
        var vm = new ViewModelThu();
        bool dangBanTrongLuc = false;

        await vm.Chay(() => { dangBanTrongLuc = vm.DangBan; return Task.CompletedTask; });

        Assert.True(dangBanTrongLuc);
        Assert.False(vm.DangBan);
        Assert.Null(vm.Loi);
    }

    [Fact]
    public async Task ChayAsync_CoLoi_GhiLoiVaTatDangBan()
    {
        var vm = new ViewModelThu();

        await vm.Chay(() => throw new InvalidOperationException("Mat ket noi broker"));

        // Nguoi dung thay thong bao de hieu, khong thay chi tiet ky thuat.
        Assert.False(vm.DangBan);
        Assert.NotNull(vm.Loi);
        Assert.DoesNotContain("broker", vm.Loi);
    }
}
