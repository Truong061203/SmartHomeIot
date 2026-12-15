using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SmartHome.Helpers;

// Border khong tu cat noi dung theo goc bo: dong cuoi co nen se lan ra goc lam goc mo.
// Dung trong Style: <Setter Property="helpers:CatTheoGoc.Bat" Value="True"/>. Gia su goc bo deu.
public static class CatTheoGoc
{
    public static readonly DependencyProperty BatProperty = DependencyProperty.RegisterAttached(
        "Bat", typeof(bool), typeof(CatTheoGoc), new PropertyMetadata(false, KhiDoiBat));

    public static bool GetBat(Border b) => (bool)b.GetValue(BatProperty);
    public static void SetBat(Border b, bool v) => b.SetValue(BatProperty, v);

    private static void KhiDoiBat(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border b) return;
        b.SizeChanged -= KhiDoiCo;
        if ((bool)e.NewValue) b.SizeChanged += KhiDoiCo;
    }

    private static void KhiDoiCo(object sender, SizeChangedEventArgs e)
    {
        var b = (Border)sender;
        if (b.Child is not UIElement con) return;
        double r = Math.Max(0, b.CornerRadius.TopLeft - b.BorderThickness.Left);
        con.Clip = new RectangleGeometry(new Rect(con.RenderSize), r, r);
    }
}
