using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Mot dong trong bang camera, kem menu ... (Sua, Bat, Tat, Xoa camera).
public sealed partial class CameraDongViewModel : ObservableObject
{
    private readonly CameraViewModel _trang;

    public CameraDongViewModel(CameraNguon camera, int stt, TrangThaiCamera trangThai, CameraViewModel trang)
    {
        Camera = camera;
        Stt = stt;
        TrangThai = trangThai;
        _trang = trang;
    }

    public CameraNguon Camera { get; }
    public int Stt { get; }
    public TrangThaiCamera TrangThai { get; }
    public string Ten => Camera.Ten;
    public bool DangBat => Camera.DangBat;
    public bool LaNguonTest => Camera.Loai != LoaiNguonCamera.Webcam;

    // Chua co nhan dien nen chua dem duoc luot
    public string HomNay { get; } = "0 lượt";

    public string MoTaNguon => Camera.Loai switch
    {
        LoaiNguonCamera.Video => "Video trên máy",
        LoaiNguonCamera.Anh => "Ảnh trên máy",
        _ => "Webcam USB",
    };

    public string MoTaTrangThai => TrangThai switch
    {
        TrangThaiCamera.DaTat => "● Đã tắt",
        TrangThaiCamera.MatHinh => "● Mất tín hiệu",
        _ => "● Đang chạy",
    };

    // So khung/giay model AI xu ly (khong phai toc do webcam), CameraViewModel cap nhat moi giay
    [ObservableProperty]
    private string _xuLy = "—";

    [ObservableProperty]
    private bool _menuMo;

    private bool ChuaBat => !DangBat;

    [RelayCommand]
    private void Sua()
    {
        MenuMo = false;
        _trang.MoSua(this);
    }

    [RelayCommand(CanExecute = nameof(ChuaBat))]
    private Task BatAsync()
    {
        MenuMo = false;
        return _trang.BatAsync(this);
    }

    [RelayCommand(CanExecute = nameof(DangBat))]
    private Task TatAsync()
    {
        MenuMo = false;
        return _trang.TatAsync(this);
    }

    // Chi mo Kiosk cho camera dang bat
    [RelayCommand(CanExecute = nameof(DangBat))]
    private void MoKiosk() => _trang.MoKiosk();

    // Camera dang bat thi chua xoa duoc
    [RelayCommand(CanExecute = nameof(ChuaBat))]
    private void Xoa()
    {
        MenuMo = false;
        _trang.HoiXoa(this);
    }
}
