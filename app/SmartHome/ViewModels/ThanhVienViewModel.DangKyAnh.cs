using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartHome.ViewModels;

// Mo hop dang ky anh khuon mat (TV31-TV35) tu nut o khung chi tiet hoac menu cua dong.
public sealed partial class ThanhVienViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoDangKyAnh))]
    private DangKyAnhViewModel? _dangKyAnh;

    public bool CoDangKyAnh => DangKyAnh != null;

    [RelayCommand]
    private void DangKyAnhChon()
    {
        if (DangChon != null) MoDangKyAnh(DangChon);
    }

    public string? DuongDanAnh(Models.ThanhVien tv) => _khuonMat.DuongDanAnhDaiDien(tv.TenDangNhap);

    public void MoDangKyAnh(ThanhVienDongViewModel dong)
    {
        if (DangKyAnh != null) return;
        var hop = _taoDangKyAnh(dong.ThanhVien);
        hop.Dong += KhiDongDangKyAnh;
        DangKyAnh = hop;
    }

    private async void KhiDongDangKyAnh(object? sender, KetQuaDangKyAnh? ketQua)
    {
        if (DangKyAnh != null) DangKyAnh.Dong -= KhiDongDangKyAnh;
        DangKyAnh = null;
        if (ketQua is null) return;
        Hop?.LamMoiAnh();
        var dong = _tatCa.FirstOrDefault(d => d.ThanhVien.Id == ketQua.Id);
        if (dong != null)
        {
            HienToast($"Đã lưu ảnh cho {dong.HoTen}.",
                dong.ThanhVien.DuocMoCua ? "Nhận diện đã bật." : "Mở cửa bằng mặt đang tắt.", null);
        }
        await TaiLaiAsync();
        var moi = _tatCa.FirstOrDefault(d => d.ThanhVien.Id == ketQua.Id);
        if (moi != null && DongHienThi.Contains(moi)) DangChon = moi;
    }
}
