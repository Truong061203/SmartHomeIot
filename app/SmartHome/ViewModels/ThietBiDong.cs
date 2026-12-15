using CommunityToolkit.Mvvm.ComponentModel;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Mot dong cong tac den/quat o man Thiet bi. Bat = trang thai ESP32 bao ve, khong phai lenh vua bam.
public sealed partial class ThietBiDong(ThietBi thietBi, string ten, string ghiChuCoDinh) : ObservableObject
{
    public ThietBi ThietBi { get; } = thietBi;
    public string Ten { get; } = ten;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GhiChu))]
    [NotifyPropertyChangedFor(nameof(ChuTrangThai))]
    [NotifyPropertyChangedFor(nameof(Mau))]
    private bool? _bat;

    // Dong phu "Bat luc 19:40 · boi truong (app)"
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GhiChu))]
    private string _lenhGanNhat = "";

    // Quat khi gas dang Canh bao: khong cho tat
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GhiChu))]
    private bool _biKhoa;

    // Gio cap nhat cuoi khi mat ESP32 ("20:31"); rong khi dang online
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GhiChu))]
    private string _capNhatLuc = "";

    // Cong tac bam duoc: ket noi ok va khong bi khoa
    [ObservableProperty] private bool _dieuKhienDuoc;

    // Dung 1 dong nhu design TB11: den co lenh gan nhat -> "Bat luc ... · boi ..."; hanh lang/quat co ghi chu co dinh
    public string GhiChu => CapNhatLuc.Length > 0 ? TenTrangThai + " · cập nhật lúc " + CapNhatLuc
        : BiKhoa ? "Đang bật · tự động do gas, khóa đến khi về An toàn"
        : ghiChuCoDinh.Length > 0 ? (ThietBi == Models.ThietBi.Quat ? TenTrangThai + " · " : "") + ghiChuCoDinh
        : LenhGanNhat.Length > 0 ? LenhGanNhat
        : TenTrangThai;

    // Nhan o man Tong quan: Bat (xanh) / Tat (xam)
    public string ChuTrangThai => TenTrangThai;
    public string Mau => Bat == true ? "xanh" : "xam";

    private string TenTrangThai => Bat switch { true => "Bật", false => "Tắt", _ => "Chưa rõ" };
}
