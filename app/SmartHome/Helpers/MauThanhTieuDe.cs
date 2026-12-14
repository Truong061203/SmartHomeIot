using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SmartHome.Helpers;

// Doi mau thanh tieu de cua so qua DWM (Windows 11). Dung trong XAML:
// helpers:MauThanhTieuDe.Nen="{StaticResource BrushNavBackground}". Windows 10 bo qua, giu mau mac dinh.
public static class MauThanhTieuDe
{
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    public static readonly DependencyProperty NenProperty = DependencyProperty.RegisterAttached(
        "Nen", typeof(SolidColorBrush), typeof(MauThanhTieuDe), new PropertyMetadata(null, KhiDoiNen));

    public static readonly DependencyProperty ChuProperty = DependencyProperty.RegisterAttached(
        "Chu", typeof(SolidColorBrush), typeof(MauThanhTieuDe), new PropertyMetadata(null, KhiDoiNen));

    public static SolidColorBrush? GetNen(Window w) => (SolidColorBrush?)w.GetValue(NenProperty);
    public static void SetNen(Window w, SolidColorBrush? v) => w.SetValue(NenProperty, v);
    public static SolidColorBrush? GetChu(Window w) => (SolidColorBrush?)w.GetValue(ChuProperty);
    public static void SetChu(Window w, SolidColorBrush? v) => w.SetValue(ChuProperty, v);

    private static void KhiDoiNen(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window w) return;
        if (new WindowInteropHelper(w).Handle != IntPtr.Zero) ApDung(w);
        else
        {
            w.SourceInitialized -= KhiCoHandle;
            w.SourceInitialized += KhiCoHandle;
        }
    }

    private static void KhiCoHandle(object? sender, EventArgs e)
    {
        if (sender is Window w) ApDung(w);
    }

    private static void ApDung(Window w)
    {
        var handle = new WindowInteropHelper(w).Handle;
        if (GetNen(w) is { } nen) DatMau(handle, DwmwaCaptionColor, nen.Color);
        if (GetChu(w) is { } chu) DatMau(handle, DwmwaTextColor, chu.Color);
    }

    // DWM nhan mau dang 0x00BBGGRR
    private static void DatMau(IntPtr handle, int thuocTinh, Color mau)
    {
        int giaTri = mau.R | (mau.G << 8) | (mau.B << 16);
        _ = DwmSetWindowAttribute(handle, thuocTinh, ref giaTri, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
}
