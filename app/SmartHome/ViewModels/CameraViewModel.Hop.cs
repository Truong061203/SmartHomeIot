using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartHome.ViewModels;

// Mo hop Them / Sua camera tren man danh sach.
public sealed partial class CameraViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHopCamera))]
    private ThemSuaCameraViewModel? _hopCamera;

    public bool CoHopCamera => HopCamera != null;

    [RelayCommand]
    private void MoThem() => MoHop(new ThamSoHopCamera(null));

    public void MoSua(CameraDongViewModel dong) => MoHop(new ThamSoHopCamera(dong.Camera));

    private void MoHop(ThamSoHopCamera thamSo)
    {
        if (HopCamera != null) return;
        var hop = _taoHop(thamSo);
        hop.Dong += KhiDongHop;
        HopCamera = hop;
    }

    private void KhiDongHop(object? sender, KetQuaHopCamera? ketQua)
    {
        if (HopCamera != null) HopCamera.Dong -= KhiDongHop;
        HopCamera = null;
        if (ketQua != null) HienToast(ketQua.TieuDe, ketQua.Phu, null);
    }
}
