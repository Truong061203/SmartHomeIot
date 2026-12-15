using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartHome.ViewModels;

// Mo hop Them / Sua thanh vien (TV21) tren man danh sach.
public sealed partial class ThanhVienViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHop))]
    private ThemSuaThanhVienViewModel? _hop;

    public bool CoHop => Hop != null;

    [RelayCommand]
    private void MoThem() => MoHop(new ThamSoHopThanhVien(null));

    public void MoSua(ThanhVienDongViewModel dong) => MoHop(new ThamSoHopThanhVien(dong.ThanhVien));

    private void MoHop(ThamSoHopThanhVien thamSo)
    {
        if (Hop != null) return;
        var hop = _taoHop(thamSo);
        hop.Dong += KhiDongHop;
        hop.YeuCauDangKyAnh += KhiHopYeuCauAnh;
        Hop = hop;
    }

    private async void KhiDongHop(object? sender, KetQuaHopThanhVien? ketQua)
    {
        if (Hop != null)
        {
            Hop.Dong -= KhiDongHop;
            Hop.YeuCauDangKyAnh -= KhiHopYeuCauAnh;
        }
        Hop = null;
        if (ketQua is null) return;
        HienToast(ketQua.TieuDe, ketQua.Phu, null);
        await TaiLaiAsync();
        var moi = _tatCa.FirstOrDefault(d => d.ThanhVien.Id == ketQua.Id);
        if (moi != null && DongHienThi.Contains(moi)) DangChon = moi;
        if (ketQua.MoDangKyAnh && moi != null) MoDangKyAnh(moi);
    }

    // Hop Sua bam Chup / Chon anh: mo hop dang ky anh de len tren, hop Sua van giu nguyen
    private void KhiHopYeuCauAnh(object? sender, EventArgs e)
    {
        var tv = Hop?.ThanhVienDangSua;
        var dong = tv is null ? null : _tatCa.FirstOrDefault(d => d.ThanhVien.Id == tv.Id);
        if (dong != null) MoDangKyAnh(dong);
    }
}
