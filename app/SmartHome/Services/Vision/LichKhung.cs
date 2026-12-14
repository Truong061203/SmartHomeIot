namespace SmartHome.Services.Vision;

// Hen lay khung theo nhip co dinh: so voi moc da hen (khong so voi lan lay truoc) va nhan khung
// den som toi da 1/4 nhip. So voi lan lay truoc thi camera gui lech vai ms lam 30 FPS tut con ~17.
internal sealed class LichKhung
{
    private readonly TimeSpan _nhip;
    private readonly TimeSpan _choSom;
    private TimeSpan? _mocHen;

    // fps <= 0: khung nao cung lay
    public LichKhung(double fps)
    {
        _nhip = fps > 0 ? TimeSpan.FromSeconds(1 / fps) : TimeSpan.Zero;
        _choSom = _nhip / 4;
    }

    public bool DenLuot(TimeSpan bayGio)
    {
        if (_nhip == TimeSpan.Zero) return true;
        if (_mocHen is null)
        {
            _mocHen = bayGio + _nhip;
            return true;
        }
        if (bayGio < _mocHen.Value - _choSom) return false;

        _mocHen += _nhip;
        // Hinh dung lau roi chay lai: bat dau nhip moi, khong lay don cac khung da lo
        if (_mocHen.Value + _choSom <= bayGio) _mocHen = bayGio + _nhip;
        return true;
    }
}
