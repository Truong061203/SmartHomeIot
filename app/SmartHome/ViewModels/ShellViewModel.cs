using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Khung chinh: menu trai theo nhom, bam muc nao thi vung phai hien trang do.
public sealed partial class ShellViewModel : ViewModelBase
{
    public ShellViewModel(Func<CameraViewModel> taoCamera)
    {
        var camera = new MucMenu("Camera", taoCamera);
        CacNhom =
        [
            new("GIÁM SÁT", [ChuaLam("Tổng quan"), ChuaLam("Thiết bị"), ChuaLam("Cửa")]),
            new("NHẬN DIỆN", [camera, ChuaLam("Thành viên"), ChuaLam("Giọng nói")]),
            new("DỮ LIỆU", [ChuaLam("Lịch sử")]),
            new("HỆ THỐNG", [ChuaLam("Kết nối"), ChuaLam("Cài đặt")]),
        ];
        Chon(camera);
    }

    public IReadOnlyList<NhomMenu> CacNhom { get; }

    // TAM THOI: chua co Dang nhap, ghi co dinh theo thiet ke
    public string TenNguoiDung { get; } = "Truong";
    public string VaiTro { get; } = "Quản trị hệ thống";
    public string ChuCaiDau => TenNguoiDung[..1].ToUpperInvariant();

    [ObservableProperty]
    private object? _trangHienTai;

    [RelayCommand]
    private void Chon(MucMenu muc)
    {
        if (muc.DangChon && TrangHienTai != null) return;

        foreach (var m in CacNhom.SelectMany(n => n.Muc))
        {
            m.DangChon = m == muc;
        }
        (TrangHienTai as IDisposable)?.Dispose();
        TrangHienTai = muc.TaoTrang();
    }

    private static MucMenu ChuaLam(string ten) => new(ten, () => new ChuaLamViewModel(ten));
}
