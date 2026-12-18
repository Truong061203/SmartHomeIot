namespace SmartHome.Services.AnNinh;

public enum KetQuaXet { KhongDoi, BatDau, KetThuc }

// Quyet dinh luc nao bat dau, luc nao het canh bao gas va ESP32 offline. Thuan, khong goi DB hay UI.
// bayGio la thoi gian troi (Stopwatch), khong phai gio may, de chinh gio Windows khong lam sai.
public sealed class XetCanhBao(TimeSpan choOffline)
{
    private const string GasCanhBao = "CANH_BAO";

    private bool _gasDangBao;
    private bool _daTungOnline;
    private TimeSpan? _offlineTu;
    private bool _offlineDangBao;

    // null: chua co so do nao, giu nguyen
    public KetQuaXet XetGas(string? trangThai)
    {
        if (trangThai is null) return KetQuaXet.KhongDoi;
        bool bao = trangThai == GasCanhBao;
        if (bao == _gasDangBao) return KetQuaXet.KhongDoi;
        _gasDangBao = bao;
        return bao ? KetQuaXet.BatDau : KetQuaXet.KetThuc;
    }

    // Chi bao khi ESP32 da tung online va mat lien tuc du choOffline; moi dot bao mot lan
    public KetQuaXet XetOffline(bool online, TimeSpan bayGio)
    {
        if (online)
        {
            _daTungOnline = true;
            _offlineTu = null;
            if (!_offlineDangBao) return KetQuaXet.KhongDoi;
            _offlineDangBao = false;
            return KetQuaXet.KetThuc;
        }
        if (!_daTungOnline || _offlineDangBao) return KetQuaXet.KhongDoi;
        _offlineTu ??= bayGio;
        if (bayGio - _offlineTu < choOffline) return KetQuaXet.KhongDoi;
        _offlineDangBao = true;
        return KetQuaXet.BatDau;
    }
}
