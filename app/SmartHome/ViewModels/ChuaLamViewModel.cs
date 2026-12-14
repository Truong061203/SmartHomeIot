using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

public sealed class ChuaLamViewModel : ViewModelBase
{
    public ChuaLamViewModel(string tenTrang)
    {
        TenTrang = tenTrang;
    }

    public string TenTrang { get; }
}
