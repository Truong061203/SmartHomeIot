using SmartHome.Models;

namespace SmartHome.Services.Blynk;

// Moi loai canh bao chi gui event bao_dong toi da 1 lan trong khoang Cach (mac dinh 60 s), tranh spam dien thoai
public sealed class GioiHanBaoDong(TimeSpan cach)
{
    private readonly Dictionary<LoaiCanhBao, DateTime> _lanCuoi = [];

    public GioiHanBaoDong() : this(TimeSpan.FromSeconds(60)) { }

    public bool ChoPhep(LoaiCanhBao loai, DateTime bayGio)
    {
        lock (_lanCuoi)
        {
            if (_lanCuoi.TryGetValue(loai, out var cu) && bayGio - cu < cach) return false;
            _lanCuoi[loai] = bayGio;
            return true;
        }
    }
}
