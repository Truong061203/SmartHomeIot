using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace SmartHome.ViewModels.Base;

// Lop cha cho moi ViewModel. ObservableObject (CommunityToolkit.Mvvm) lo phan
// bao thay doi thuoc tinh (INotifyPropertyChanged) de View tu cap nhat.
public abstract partial class ViewModelBase : ObservableObject
{
    protected ILogger Logger { get; }

    protected ViewModelBase(ILogger? logger = null)
    {
        Logger = logger ?? NullLogger.Instance;
    }

    // true khi dang xu ly (dang gui lenh, dang dang nhap...) de View hien "Dang xu ly..." va khoa nut.
    [ObservableProperty]
    private bool _dangBan;

    // Thong bao loi cho nguoi dung; rong la khong co loi.
    [ObservableProperty]
    private string? _loi;

    // Chay mot tac vu tu nut bam: tu bat/tat DangBan, bat loi, ghi log Error,
    // hien thong bao de hieu cho nguoi dung (chi tiet ky thuat chi nam trong log).
    protected async Task ChayAsync(Func<Task> tacVu, string thongBaoLoi = "Thao tác không thành công, vui lòng thử lại.")
    {
        if (DangBan) return;
        DangBan = true;
        Loi = null;
        try
        {
            await tacVu();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "{ViewModel}: {ThongBao}", GetType().Name, thongBaoLoi);
            Loi = thongBaoLoi;
        }
        finally
        {
            DangBan = false;
        }
    }
}
