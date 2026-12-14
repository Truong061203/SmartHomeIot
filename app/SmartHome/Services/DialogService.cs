using Microsoft.Win32;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels;
using SmartHome.Views;

namespace SmartHome.Services;

public sealed class DialogService : IDialogService
{
    private readonly Func<KioskViewModel> _taoKiosk;
    private KioskWindow? _kiosk;

    public DialogService(Func<KioskViewModel> taoKiosk)
    {
        _taoKiosk = taoKiosk;
    }

    public void MoKiosk()
    {
        if (_kiosk != null)
        {
            _kiosk.Activate();
            return;
        }
        var vm = _taoKiosk();
        var cuaSo = new KioskWindow { DataContext = vm };
        vm.YeuCauDong += (_, _) => cuaSo.Close();
        cuaSo.Closed += (_, _) =>
        {
            vm.Dispose();
            _kiosk = null;
        };
        _kiosk = cuaSo;
        cuaSo.Show();
    }

    public string? ChonFile(string tieuDe, string boLoc)
    {
        var hop = new OpenFileDialog { Title = tieuDe, Filter = boLoc, CheckFileExists = true };
        return hop.ShowDialog() == true ? hop.FileName : null;
    }
}
