using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Cai dat (ST11-ST31): 3 tab Nhan dien, Cua va lenh, Du lieu. Chi Admin thay menu nay.
// Nhan Luu thi ghi data/settings.json va ap len cau hinh dang chay.
public sealed partial class CaiDatViewModel : ViewModelBase
{
    private readonly ICaiDatService _caiDat;
    private readonly IKhuonMatService _khuonMat;
    private readonly CauHinhNhanDien _nhanDien;
    private readonly CauHinhCamera _camera;
    private readonly Func<DoiPinViewModel> _taoDoiPin;
    private readonly DongSoCaiDat[] _tatCa;

    public CaiDatViewModel(ICaiDatService caiDat, IKhuonMatService khuonMat, IOptions<CauHinhNhanDien> nhanDien, IOptions<CauHinhCamera> camera,
        ThongTinDuLieu duLieu, Func<DoiPinViewModel> taoDoiPin, ILogger<CaiDatViewModel> logger) : base(logger)
    {
        _caiDat = caiDat;
        _khuonMat = khuonMat;
        _nhanDien = nhanDien.Value;
        _camera = camera.Value;
        _taoDoiPin = taoDoiPin;
        DuLieu = duLieu;

        var g = _caiDat.Doc().ThamSo ?? ThamSoHeThong.TuCauHinh(_nhanDien, _camera);
        int luong = Environment.ProcessorCount;
        Nguong = new("Ngưỡng giống nhau", "Điểm giống tối thiểu để coi là cùng một người. Cao hơn: ít nhận nhầm nhưng dễ bỏ sót. Mặc định 0.45.",
            "", 0.30, 0.80, 0.01, g.Nguong, coThanhTruot: true);
        SoKhung = new("Số khung liên tiếp", "Cần ra cùng một người trong bấy nhiêu khung hình liên tiếp mới mở cửa.", "khung", 1, 10, 1, g.SoKhungLienTiep);
        MatNho = new("Mặt nhỏ nhất", "Mặt rộng dưới mức này bị bỏ qua (người còn đứng xa).", "px", 40, 300, 10, g.MatNhoNhatPx);
        SoLuong = new("Số luồng xử lý", $"Số luồng CPU dùng để tìm mặt và lấy embedding. Máy này có {luong} luồng. Mặc định 2. Lưu xong app nạp lại model, camera dừng khoảng 2 giây.",
            "luồng", 1, luong, 1, Math.Min(g.SoLuong, luong));
        Fps = new("Tốc độ nhận diện", "Số khung hình mỗi giây đưa vào tìm mặt và nhận diện, từ 5 đến 20. Mặc định 10. Thấp hơn: nhẹ máy nhưng mở cửa chậm hơn.",
            "khung/giây", 5, 20, 1, g.FpsNhanDien);
        Nghi = new("Nghỉ sau khi mở cửa", "Sau mỗi lần mở cửa, tạm dừng nhận diện để không mở lại liên tục.", "giây", 0, 60, 1, g.NghiGiay);
        ChanTrung = new("Chặn ảnh đăng ký trùng", "Ảnh mới giống ảnh của người khác từ mức này trở lên thì bị từ chối. Nếu cao hơn Ngưỡng giống nhau thì app dùng Ngưỡng giống nhau.", "", 0.50, 0.95, 0.01, g.ChanTrung);
        HanLenh = new("Hạn lệnh mở cửa", "Lệnh đến ESP32 sau thời gian này thì bị bỏ, để lệnh trễ không mở cửa bất ngờ.", "giây", 2, 60, 1, g.HanLenhGiay);

        CacDongNhanDien = [Nguong, SoKhung, MatNho, SoLuong, Fps, Nghi, ChanTrung];
        _tatCa = [.. CacDongNhanDien, HanLenh];
        foreach (var d in _tatCa) d.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(DongSoCaiDat.CoDoi)) CapNhatDem(); };
        DuLieu.Lam();
    }

    public DongSoCaiDat Nguong { get; }
    public DongSoCaiDat SoKhung { get; }
    public DongSoCaiDat MatNho { get; }
    public DongSoCaiDat SoLuong { get; }
    public DongSoCaiDat Fps { get; }
    public DongSoCaiDat Nghi { get; }
    public DongSoCaiDat ChanTrung { get; }
    public DongSoCaiDat HanLenh { get; }
    public IReadOnlyList<DongSoCaiDat> CacDongNhanDien { get; }
    public IReadOnlyList<DongSoCaiDat> CacDongCua => [HanLenh];
    public ThongTinDuLieu DuLieu { get; }

    [ObservableProperty] private bool _tabNhanDien = true;
    [ObservableProperty] private bool _tabCua;
    [ObservableProperty][NotifyPropertyChangedFor(nameof(CoFooter))] private bool _tabDuLieu;
    public bool CoFooter => !TabDuLieu;

    public int SoThayDoi => _tatCa.Count(d => d.CoDoi);
    public bool CoThayDoi => SoThayDoi > 0;
    public string TrangThaiLuu => CoThayDoi ? $"Có {SoThayDoi} thay đổi chưa lưu" : "Đã lưu";

    private void CapNhatDem()
    {
        OnPropertyChanged(nameof(SoThayDoi));
        OnPropertyChanged(nameof(CoThayDoi));
        OnPropertyChanged(nameof(TrangThaiLuu));
        LuuCommand.NotifyCanExecuteChanged();
        HoanNguyenCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CoThayDoi))]
    private void HoanNguyen()
    {
        foreach (var d in _tatCa) d.HoanNguyen();
    }

    [RelayCommand(CanExecute = nameof(CoThayDoi))]
    private async Task Luu()
    {
        var ts = DocDaChinh();
        var caiDat = _caiDat.Doc();
        caiDat.ThamSo = ts;
        _caiDat.Luu(caiDat);
        ts.ApDung(_nhanDien, _camera);
        foreach (var d in _tatCa) d.ChotGoc();
        Logger.LogInformation("Đã lưu cài đặt hệ thống ({SoThayDoi} giá trị đổi)", _tatCa.Length);
        // Nguong doi thi cap trung mat cung doi
        await _khuonMat.NapMauAsync();
    }

    private ThamSoHeThong DocDaChinh() => new()
    {
        Nguong = Nguong.GiaTri,
        SoKhungLienTiep = (int)SoKhung.GiaTri,
        MatNhoNhatPx = (int)MatNho.GiaTri,
        SoLuong = (int)SoLuong.GiaTri,
        FpsNhanDien = (int)Fps.GiaTri,
        NghiGiay = (int)Nghi.GiaTri,
        ChanTrung = ChanTrung.GiaTri,
        HanLenhGiay = (int)HanLenh.GiaTri,
    };

    // ---- Hop Doi PIN chung (ST22) ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHopPin))]
    private DoiPinViewModel? _hopPin;

    public bool CoHopPin => HopPin != null;

    [RelayCommand]
    private void MoDoiPin()
    {
        if (HopPin != null) return;
        var hop = _taoDoiPin();
        hop.Dong += (_, _) => { HopPin = null; hop.Dispose(); };
        HopPin = hop;
    }
}
