using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartHome.ViewModels;

public enum GiaiDoanEsp32
{
    Online,
    // Vua mat: xoay "dang ket noi lai" toi da GiayCho giay
    DangNoiLai,
    Mat,
    // Vua co lai: o xanh GiayBaoXanh giay roi an
    VuaNoiLai,
}

// Trang thai dai banner tren cung man Thiet bi (TB32): Online -> mat -> dang noi lai -> mat han -> vua noi lai -> Online.
public sealed partial class DaiNoiEsp32 : ObservableObject, IDisposable
{
    private const int GiayCho = 10;
    private const int GiayBaoXanh = 5;

    private readonly DispatcherTimer _nhip = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime _matLuc;
    private DateTime _noiLaiLuc;
    private int _giayMat;

    public DaiNoiEsp32()
    {
        _nhip.Tick += (_, _) => Nhip();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HienBanner), nameof(DangNoiLai), nameof(VuaNoiLai), nameof(Tieu), nameof(ChuChip))]
    private GiaiDoanEsp32 _giaiDoan = GiaiDoanEsp32.Online;

    // Phan chu thuong sau tieu de, doi moi giay khi dang cho
    [ObservableProperty] private string _chu = "";

    public bool HienBanner => GiaiDoan != GiaiDoanEsp32.Online;
    public bool DangNoiLai => GiaiDoan == GiaiDoanEsp32.DangNoiLai;
    public bool VuaNoiLai => GiaiDoan == GiaiDoanEsp32.VuaNoiLai;

    public string Tieu => GiaiDoan switch
    {
        GiaiDoanEsp32.DangNoiLai => "Đang kết nối lại ESP32…",
        GiaiDoanEsp32.VuaNoiLai => "ESP32 đã kết nối lại",
        _ => "Mất kết nối ESP32",
    };

    public string ChuChip => GiaiDoan switch
    {
        GiaiDoanEsp32.DangNoiLai => "Đang nối lại",
        GiaiDoanEsp32.Mat => "Mất kết nối",
        _ => "Đã kết nối",
    };

    // chuMat: cau hien khi da mat han (gio cap nhat cuoi, lenh bi khoa)
    public void Cap(bool online, string chuMat, bool lanDau)
    {
        _chuMat = chuMat;
        if (online)
        {
            if (GiaiDoan is GiaiDoanEsp32.DangNoiLai or GiaiDoanEsp32.Mat)
            {
                _noiLaiLuc = DateTime.Now;
                _giayMat = Math.Max(1, (int)(_noiLaiLuc - _matLuc).TotalSeconds);
                GiaiDoan = GiaiDoanEsp32.VuaNoiLai;
                Chu = string.Create(CultureInfo.InvariantCulture, $" · đã mất {_giayMat} giây. Công tắc và nút mở cửa dùng lại được.");
                _nhip.Start();
            }
            return;
        }
        if (GiaiDoan is GiaiDoanEsp32.DangNoiLai or GiaiDoanEsp32.Mat) { if (GiaiDoan == GiaiDoanEsp32.Mat) Chu = chuMat; return; }
        _matLuc = DateTime.Now;
        // Mo man khi ESP32 da mat tu truoc thi khong xoay: khong biet mat tu luc nao
        GiaiDoan = lanDau ? GiaiDoanEsp32.Mat : GiaiDoanEsp32.DangNoiLai;
        Chu = lanDau ? chuMat : ChuDem(0);
        if (!lanDau) _nhip.Start();
    }

    private string _chuMat = "";

    // Dong phu khi mat han: gio that nhan so lieu cuoi tu ESP32 (null = chua nhan lan nao) + phan huong dan
    public static string ChuMat(DateTime? lucCuoi, string phu)
    {
        string dau = lucCuoi is { } luc
            ? string.Create(CultureInfo.InvariantCulture, $"Lần cuối nhận số liệu từ ESP32 lúc {luc:HH:mm}")
            : "Chưa nhận được số liệu nào từ ESP32";
        return $" · {dau}. {phu}";
    }

    private static string ChuDem(int giay) =>
        string.Create(CultureInfo.InvariantCulture, $" · đã {giay} giây, đang thử lại. Lệnh từ app tạm khóa.");

    private void Nhip()
    {
        if (GiaiDoan == GiaiDoanEsp32.DangNoiLai)
        {
            int giay = (int)(DateTime.Now - _matLuc).TotalSeconds;
            if (giay >= GiayCho)
            {
                GiaiDoan = GiaiDoanEsp32.Mat;
                Chu = _chuMat;
                _nhip.Stop();
                return;
            }
            Chu = ChuDem(giay);
        }
        else if (GiaiDoan == GiaiDoanEsp32.VuaNoiLai && (DateTime.Now - _noiLaiLuc).TotalSeconds >= GiayBaoXanh)
        {
            GiaiDoan = GiaiDoanEsp32.Online;
            _nhip.Stop();
        }
    }

    public void Dispose() => _nhip.Stop();
}
