using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Mot toast canh bao. LaVang: dai mau vang (offline), con lai do.
public sealed record ToastCanhBao(LoaiCanhBao Loai, string TieuDe, string Phu, bool LaVang);

// Toast canh bao goc phai tren cua Shell, moi loai mot toast, loai moi nhat nam tren.
// Nguoi la tu tat sau 10 s; gas va offline tu tat khi het canh bao; dot nhap giu den khi bam Dong.
public sealed partial class CanhBaoNoiViewModel : ViewModelBase, IDisposable
{
    private readonly ICanhBaoService _canhBao;
    private readonly IAmBaoService _amBao;
    private readonly VaiTro _vaiTro;
    private readonly DispatcherTimer _tuTat = new() { Interval = TimeSpan.FromSeconds(10) };
    private bool _daDong;

    public CanhBaoNoiViewModel(ICanhBaoService canhBao, IAmBaoService amBao, IPhienDangNhap phien)
    {
        _canhBao = canhBao;
        _amBao = amBao;
        _vaiTro = phien.HienTai?.VaiTro ?? VaiTro.Khach;
        _tuTat.Tick += KhiHetGio;
        _canhBao.CoCanhBao += KhiCoCanhBao;
        _canhBao.HetCanhBao += KhiHetCanhBao;
        if (_canhBao.GasDangBao is { } gas) Hien(gas);
    }

    // Shell gan vao: mo Lich su, tab Canh bao
    public Action? XemLichSu { get; set; }

    public ObservableCollection<ToastCanhBao> CacToast { get; } = [];

    [RelayCommand]
    private void Dong(ToastCanhBao toast) => Bo(toast.Loai);

    [RelayCommand]
    private void Xem(ToastCanhBao toast)
    {
        Bo(toast.Loai);
        XemLichSu?.Invoke();
    }

    public void Dispose()
    {
        _daDong = true;
        _canhBao.CoCanhBao -= KhiCoCanhBao;
        _canhBao.HetCanhBao -= KhiHetCanhBao;
        _tuTat.Stop();
        _tuTat.Tick -= KhiHetGio;
        CacToast.Clear();
        _amBao.Tat();
    }

    private void KhiCoCanhBao(object? sender, CanhBao c) => Application.Current?.Dispatcher.InvokeAsync(() => Hien(c));

    private void KhiHetCanhBao(object? sender, LoaiCanhBao loai) => Application.Current?.Dispatcher.InvokeAsync(() => Bo(loai));

    private void KhiHetGio(object? sender, EventArgs e) => Bo(LoaiCanhBao.NguoiLa);

    private void Hien(CanhBao c)
    {
        if (_daDong || !PhanQuyen.ThayCanhBao(_vaiTro, c.Loai)) return;
        Bo(c.Loai);
        var dong = new CanhBaoTongQuan(c);
        CacToast.Insert(0, new ToastCanhBao(c.Loai, dong.Tieu, dong.Phu, c.Loai == LoaiCanhBao.Offline));
        if (c.Loai == LoaiCanhBao.Gas) _amBao.KeuLap();
        else if (c.Loai == LoaiCanhBao.DotNhap) _amBao.KeuMotLan();
        else if (c.Loai == LoaiCanhBao.NguoiLa) _tuTat.Start();
    }

    private void Bo(LoaiCanhBao loai)
    {
        if (CacToast.FirstOrDefault(t => t.Loai == loai) is not { } toast) return;
        CacToast.Remove(toast);
        if (loai == LoaiCanhBao.Gas) _amBao.Tat();
        if (loai == LoaiCanhBao.NguoiLa) _tuTat.Stop();
    }
}
