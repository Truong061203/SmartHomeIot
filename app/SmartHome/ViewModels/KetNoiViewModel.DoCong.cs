using System.IO;
using System.Security;
using System.Windows.Threading;

namespace SmartHome.ViewModels;

// Tu do cam/rut cap USB khi dang mo man Ket noi: moi 0,85 s doc danh sach cong USB (khong mo cong)
public sealed partial class KetNoiViewModel
{
    private readonly DispatcherTimer _doCong = new() { Interval = TimeSpan.FromMilliseconds(850) };
    private bool _dangDocCong;

    private void BatDauDoCong()
    {
        _doCong.Tick += KhiDoCong;
        _doCong.Start();
    }

    private void DungDoCong()
    {
        _doCong.Stop();
        _doCong.Tick -= KhiDoCong;
    }

    private async void KhiDoCong(object? sender, EventArgs e)
    {
        if (_dangDocCong || _daDong) return;
        _dangDocCong = true;
        try
        {
            var cong = await DocCongAsync();
            // Tiep tuc theo doi rut cap trong luc firmware dang quet
            if (!_daDong) _ = KiemTraCongAsync(cong);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            ThongBaoCong = "Không đọc được danh sách cổng USB.";
        }
        finally { _dangDocCong = false; }
    }
}
