using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Khung chinh: menu trai theo nhom, bam muc nao thi vung phai hien trang do.
// Cac ham tao trang trong menu, gom lai de constructor gon
public sealed record CacTrangShell(
    Func<CameraViewModel> Camera, Func<TongQuanViewModel> TongQuan, Func<ThanhVienViewModel> ThanhVien,
    Func<ThietBiCuaViewModel> ThietBiCua, Func<LichSuViewModel> LichSu, Func<CaiDatViewModel> CaiDat,
    Func<KetNoiViewModel> KetNoi, Func<GiongNoiViewModel> GiongNoi);

public sealed partial class ShellViewModel : ViewModelBase, IDisposable
{
    private readonly IPhienDangNhap _phien;

    public ShellViewModel(CacTrangShell trang, IPhienDangNhap phien, Func<CanhBaoNoiViewModel> taoCanhBao)
    {
        _phien = phien;
        var nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở Shell khi chưa đăng nhập");
        TenNguoiDung = nguoi.HoTen;
        TenDangNhap = nguoi.TenDangNhap;
        VaiTro = TenVaiTro(nguoi.VaiTro);

        CacNhom = DungMenu(nguoi.VaiTro, trang);
        Chon(CacNhom.SelectMany(n => n.Muc).First());
        CanhBaoNoi = taoCanhBao();
        CanhBaoNoi.XemLichSu = XemCanhBao;
    }

    // Toast canh bao goc phai tren, hien tren moi trang
    public CanhBaoNoiViewModel CanhBaoNoi { get; }

    public IReadOnlyList<NhomMenu> CacNhom { get; }

    public string TenNguoiDung { get; }
    public string TenDangNhap { get; }
    public string VaiTro { get; }
    public string ChuCaiDau => TenNguoiDung.Length > 0 ? TenNguoiDung[..1].ToUpperInvariant() : "?";

    [ObservableProperty]
    private object? _trangHienTai;

    // Menu tai khoan bat len tu the nguoi dung goc duoi menu trai
    [ObservableProperty]
    private bool _menuTaiKhoanMo;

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
        if (TrangHienTai is TongQuanViewModel tq) tq.DiDen = DiDenMuc;
    }

    // Lien ket tren Tong quan ("Lich su", "Thiet bi & Cua"); khong co muc thi bo qua (vai tro khong thay)
    private void DiDenMuc(string ten)
    {
        if (CacNhom.SelectMany(n => n.Muc).FirstOrDefault(m => m.Ten == ten) is { } muc) Chon(muc);
    }

    private void XemCanhBao()
    {
        DiDenMuc("Lịch sử");
        if (TrangHienTai is LichSuViewModel lichSu) lichSu.Tab = 2;
    }

    // App nghe IPhienDangNhap.ThayDoi de dong Shell, mo lai cua so dang nhap
    [RelayCommand]
    private void DangXuat()
    {
        MenuTaiKhoanMo = false;
        _phien.Dat(null);
    }

    // Shell dong (dang xuat hoac tat app): tat trang dang mo, vi du camera
    public void Dispose()
    {
        CanhBaoNoi.Dispose();
        (TrangHienTai as IDisposable)?.Dispose();
        TrangHienTai = null;
    }

    private static string TenVaiTro(Models.VaiTro vaiTro) => vaiTro switch
    {
        Models.VaiTro.Admin => "Quản trị hệ thống",
        Models.VaiTro.ThanhVien => "Thành viên",
        _ => "Khách",
    };

    // Chi dung muc ma vai tro duoc thay (PhanQuyen.ThayMenu), bo nhom rong.
    // Muc dau tien cua menu la trang mo mac dinh.
    private static List<NhomMenu> DungMenu(
        Models.VaiTro vaiTro, CacTrangShell trang)
    {
        (string Nhom, string Ma, MucMenu Muc)[] tatCa =
        [
            ("NHẬN DIỆN", MaTrang.Camera, new MucMenu("Camera", trang.Camera)),
            ("GIÁM SÁT", MaTrang.TongQuan, new MucMenu("Tổng quan", trang.TongQuan)),
            ("GIÁM SÁT", MaTrang.ThietBiCua, new MucMenu("Thiết bị & Cửa", trang.ThietBiCua)),
            ("NHẬN DIỆN", MaTrang.ThanhVien, new MucMenu("Thành viên", trang.ThanhVien)),
            ("NHẬN DIỆN", MaTrang.GiongNoi, new MucMenu("Giọng nói", trang.GiongNoi)),
            ("DỮ LIỆU", MaTrang.LichSu, new MucMenu("Lịch sử", trang.LichSu)),
            ("HỆ THỐNG", MaTrang.KetNoi, new MucMenu("Kết nối", trang.KetNoi)),
            ("HỆ THỐNG", MaTrang.CaiDat, new MucMenu("Cài đặt", trang.CaiDat)),
        ];
        string[] thuTuNhom = ["GIÁM SÁT", "NHẬN DIỆN", "DỮ LIỆU", "HỆ THỐNG"];
        var duocThay = tatCa.Where(m => PhanQuyen.ThayMenu(vaiTro, m.Ma)).ToList();
        return thuTuNhom
            .Select(nhom => new NhomMenu(nhom, duocThay.Where(m => m.Nhom == nhom).Select(m => m.Muc).ToList()))
            .Where(n => n.Muc.Count > 0)
            .ToList();
    }
}
