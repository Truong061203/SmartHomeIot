using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartHome.ViewModels;

// Mot dong so trong man Cai dat (CD11, CD21): ten, mo ta, o gia tri co nut -/+, tuy chon thanh truot.
public sealed partial class DongSoCaiDat : ObservableObject
{
    private double _goc;

    public DongSoCaiDat(string ten, string moTa, string donVi, double nho, double lon, double buoc, double giaTri,
        bool coThanhTruot = false)
    {
        Ten = ten;
        MoTa = moTa;
        DonVi = donVi;
        Nho = nho;
        Lon = lon;
        Buoc = buoc;
        CoThanhTruot = coThanhTruot;
        _goc = giaTri;
        _giaTri = giaTri;
    }

    public string Ten { get; }
    public string MoTa { get; }
    public string DonVi { get; }
    public double Nho { get; }
    public double Lon { get; }
    public double Buoc { get; }
    public bool CoThanhTruot { get; }
    public string NhanNho => Dinh(Nho);
    public string NhanLon => Dinh(Lon);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HienThi), nameof(CoDoi))]
    private double _giaTri;

    public string HienThi => Dinh(GiaTri);
    public bool CoDoi => Math.Abs(GiaTri - _goc) > 1e-9;

    partial void OnGiaTriChanged(double value)
    {
        double dung = Math.Round(Math.Clamp(value, Nho, Lon) / Buoc) * Buoc;
        dung = Math.Round(dung, 4);
        if (Math.Abs(dung - value) > 1e-9) GiaTri = dung;
    }

    // Goi sau khi luu: gia tri hien tai thanh gia tri goc
    public void ChotGoc()
    {
        _goc = GiaTri;
        OnPropertyChanged(nameof(CoDoi));
    }

    public void HoanNguyen() => GiaTri = _goc;

    [RelayCommand]
    private void Tang() => GiaTri += Buoc;

    [RelayCommand]
    private void Giam() => GiaTri -= Buoc;

    private string Dinh(double v) => v.ToString(Buoc < 1 ? "0.00" : "0", CultureInfo.InvariantCulture);
}
