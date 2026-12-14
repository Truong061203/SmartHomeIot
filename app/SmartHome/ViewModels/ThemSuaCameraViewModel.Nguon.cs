using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Muc trong o chon do phan giai; Muc null = Tu dong
public sealed record LuaChonDoPhanGiai(string Nhan, DoPhanGiai? Muc, string Phu)
{
    public override string ToString() => Nhan;
}

// Hop camera: do webcam tren may, chon do phan giai, chon file video/anh test.
public sealed partial class ThemSuaCameraViewModel
{
    // Duoi muc nay mat o xa nho hon 80 px, khong dua vao danh sach chon
    private static readonly DoPhanGiai NhoNhat = new(640, 480);
    private static readonly DoPhanGiai Hd = new(1280, 720);

    private DoPhanGiai? _tuDong;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KhongThayWebcam))]
    private IReadOnlyList<WebcamTimThay> _danhSachWebcam = [];

    [ObservableProperty]
    private WebcamTimThay? _webcamChon;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KhongThayWebcam))]
    private bool _dangTim;

    [ObservableProperty]
    private IReadOnlyList<LuaChonDoPhanGiai> _cacMuc = [];

    [ObservableProperty]
    private LuaChonDoPhanGiai? _mucChon;

    [ObservableProperty]
    private string _goiYDoPhanGiai = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoFile), nameof(ChuaCoFile), nameof(TenFile), nameof(NutChonFile))]
    private string? _duongDanFile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MoTaFile))]
    private ThongTinFile? _thongTinFile;

    [ObservableProperty]
    private bool _lapLai = true;

    public bool KhongThayWebcam => !DangTim && DanhSachWebcam.Count == 0;
    public bool CoFile => DuongDanFile != null;
    public bool ChuaCoFile => !CoFile;
    public string TenFile => Path.GetFileName(DuongDanFile) ?? "";
    public string NutChonFile => CoFile ? "Chọn file khác" : "Chọn file";
    public string TieuDeFile => LaVideo ? "File video test" : "File ảnh test";

    public string MoTaFile => ThongTinFile switch
    {
        null => "Chưa đọc được file",
        var f when LaVideo => $"{f.ThoiLuong:mm\\:ss} · {f.Rong} × {f.Cao} · {f.Fps:0} fps",
        var f => $"{f.Rong} × {f.Cao}",
    };

    [RelayCommand]
    private Task TimLaiAsync() => TimWebcamAsync();

    [RelayCommand]
    private Task KiemTraLaiAsync() => MoXemTruocAsync();

    private async Task TimWebcamAsync()
    {
        DangTim = true;
        CapNhatChanDuoi();
        var ds = await Task.Run(_nguon.TimWebcam);
        DangTim = false;
        DanhSachWebcam = ds;

        string? muon = WebcamChon?.DuongDan ?? _dangSua?.DuongDanThietBi;
        WebcamChon = ds.FirstOrDefault(w => w.DuongDan == muon)
            ?? ds.FirstOrDefault(w => _dangSua != null && w.ChiSo.ToString(CultureInfo.InvariantCulture) == _dangSua.Nguon)
            ?? ds.FirstOrDefault(w => !DaCoTrongDanhSach(w))
            ?? (ds.Count > 0 ? ds[0] : null);
        CapNhatChanDuoi();
    }

    partial void OnWebcamChonChanged(WebcamTimThay? value)
    {
        if (value != null) DatTenTuDong(value.Ten);
        ChayNen(NapDoPhanGiaiAsync);
    }

    private async Task NapDoPhanGiaiAsync()
    {
        var webcam = WebcamChon;
        IReadOnlyList<DoPhanGiai> cacMuc = webcam is null ? [] : await Task.Run(() => _nguon.LayDoPhanGiai(webcam.DuongDan));
        var duDung = cacMuc.Where(m => m.Rong >= NhoNhat.Rong && m.Cao >= NhoNhat.Cao).ToList();
        _tuDong = ChonTuDong(duDung);

        var luaChon = new List<LuaChonDoPhanGiai> { new("Tự động", null, " · chọn mức cao nhất camera hỗ trợ") };
        luaChon.AddRange(duDung.Select(m => new LuaChonDoPhanGiai(m.ToString(), m, "")));
        CacMuc = luaChon;

        var daLuu = _dangSua?.Rong is int rong && _dangSua.Cao is int cao ? new DoPhanGiai(rong, cao) : null;
        MucChon = luaChon.FirstOrDefault(l => daLuu != null && l.Muc == daLuu) ?? luaChon[0];
    }

    // "Tu dong": muc cao nhat khong vuot muc mac dinh trong appsettings (1280x720); khong co thi muc nho nhat
    private DoPhanGiai? ChonTuDong(List<DoPhanGiai> cacMuc) =>
        cacMuc.Where(m => m.SoDiem <= _macDinh.SoDiem).MaxBy(m => m.SoDiem) ?? cacMuc.MinBy(m => m.SoDiem);

    partial void OnMucChonChanged(LuaChonDoPhanGiai? value)
    {
        var muc = value?.Muc ?? _tuDong;
        string xa = muc != null && muc.SoDiem >= Hd.SoDiem ? " · nhận rõ mặt tới khoảng 3 m" : "";
        GoiYDoPhanGiai = LaSua ? "Đổi độ phân giải thì camera khởi động lại 1–2 giây."
            : value?.Muc is null && muc != null ? $"Tự động {muc}{xa}"
            : muc != null ? $"{muc}{xa}" : "";
        ChayNen(MoXemTruocAsync);
    }

    [RelayCommand]
    private async Task ChonFileAsync()
    {
        string boLoc = LaVideo
            ? "Video (*.mp4;*.avi;*.mkv;*.mov;*.wmv)|*.mp4;*.avi;*.mkv;*.mov;*.wmv"
            : "Ảnh (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
        string? file = _hopThoai.ChonFile(LaVideo ? "Chọn file video test" : "Chọn file ảnh test", boLoc);
        if (file != null) await NapFileAsync(file);
    }

    private async Task NapFileAsync(string file)
    {
        await DongXemTruocAsync();
        DuongDanFile = file;
        var loai = Loai;
        ThongTinFile = await Task.Run(() => _nguon.DocFile(file, loai));
        DatTenTuDong(Path.GetFileNameWithoutExtension(file));
        CapNhatChanDuoi();
        if (ThongTinFile != null) await MoXemTruocAsync();
    }

    partial void OnLapLaiChanged(bool value)
    {
        if (LaVideo && CoFile) ChayNen(MoXemTruocAsync);
    }

    // Ten tu dien theo webcam/file chi khi nguoi dung chua tu go ten
    private void DatTenTuDong(string ten)
    {
        if (!string.IsNullOrWhiteSpace(Ten) && Ten != _tenTuDong) return;
        _tenTuDong = ten;
        Ten = ten;
    }

    private bool DaCoTrongDanhSach(WebcamTimThay webcam) =>
        _danhSach.DanhSach.Any(c => c != _dangSua && c.Loai == LoaiNguonCamera.Webcam
            && (c.DuongDanThietBi ?? c.Nguon) == webcam.DuongDan);
}
