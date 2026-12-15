using System.Windows;
using System.Windows.Controls;

namespace SmartHome.Helpers;

// PasswordBox.Password khong binding duoc (WPF chan de khong giu mat khau trong DependencyProperty).
// Thuoc tinh gan kem nay chep qua lai giua PasswordBox va ViewModel: helpers:MatKhauBinding.MatKhau="{Binding MatKhau}".
public static class MatKhauBinding
{
    public static readonly DependencyProperty MatKhauProperty = DependencyProperty.RegisterAttached(
        "MatKhau", typeof(string), typeof(MatKhauBinding),
        // Mac dinh null de lan binding dau ("") van goi KhiMatKhauDoi va gan su kien
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, KhiMatKhauDoi));

    private static readonly DependencyProperty DaGanProperty = DependencyProperty.RegisterAttached(
        "DaGan", typeof(bool), typeof(MatKhauBinding));

    public static string GetMatKhau(DependencyObject d) => (string)d.GetValue(MatKhauProperty);

    public static void SetMatKhau(DependencyObject d, string value) => d.SetValue(MatKhauProperty, value);

    private static void KhiMatKhauDoi(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not PasswordBox o) return;

        if (!(bool)o.GetValue(DaGanProperty))
        {
            o.SetValue(DaGanProperty, true);
            o.PasswordChanged += (_, _) => SetMatKhau(o, o.Password);
        }

        string moi = e.NewValue as string ?? "";
        if (o.Password != moi) o.Password = moi;
    }
}
