using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartHome.ViewModels;

public sealed partial class MucMenu : ObservableObject
{
    public MucMenu(string ten, Func<object> taoTrang)
    {
        Ten = ten;
        TaoTrang = taoTrang;
    }

    public string Ten { get; }

    public Func<object> TaoTrang { get; }

    [ObservableProperty]
    private bool _dangChon;
}

public sealed record NhomMenu(string TieuDe, IReadOnlyList<MucMenu> Muc);
