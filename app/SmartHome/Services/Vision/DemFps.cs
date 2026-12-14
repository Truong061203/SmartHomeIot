namespace SmartHome.Services.Vision;

// Dem so khung trong moi giay; tra ve FPS khi du 1 giay, con lai tra null.
internal sealed class DemFps
{
    private static readonly TimeSpan MotGiay = TimeSpan.FromSeconds(1);

    private TimeSpan? _batDau;
    private int _soKhung;

    public double? Dem(TimeSpan bayGio)
    {
        _batDau ??= bayGio;
        _soKhung++;
        var daQua = bayGio - _batDau.Value;
        if (daQua < MotGiay) return null;

        double fps = _soKhung / daQua.TotalSeconds;
        _batDau = bayGio;
        _soKhung = 0;
        return fps;
    }
}
