namespace SmartHome.Helpers;

/// <summary>
/// Cap ma tang dan cho moi lenh thiet bi (L-0001, L-0002...) de lan theo log cua rieng lenh do.
/// Dem lai tu 1 moi lan chay app. Khong dung de dinh danh lau dai, chi de do log.
/// Boi dieu phoi day ma nay vao LogContext duoi ten "MaLenhHienThi", dang " {L-0042}"
/// (co dau cach dau, khong dau cach cuoi) de khop voi mau dong log trong App.xaml.cs.
/// </summary>
public static class MaLenh
{
    private static int _soThuTu;

    public static string TaoMoi() => $"L-{Interlocked.Increment(ref _soThuTu):0000}";
}
