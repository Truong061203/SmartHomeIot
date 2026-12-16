using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Voice;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

public enum TrangThaiMic { Ranh, DangGhi, DangXuLy, KhongCoMic }

public sealed record TinNhanGiongNoi(bool CuaNguoiDung, string NoiDung, LoaiTinNhanGiongNoi Loai, IReadOnlyList<string>? Chip = null);

public enum LoaiTinNhanGiongNoi { NguoiDung, ThanhCong, TraLoiCamBien, KhongHieu, TuChoiCua, Esp32MatKetNoi }

public sealed record GiongNoiDichVu(
    IGhiAmService GhiAm, INhanDangGiongNoiService NhanDang, IDieuPhoiService DieuPhoi, IMqttService Mqtt);

public sealed partial class GiongNoiViewModel : ViewModelBase, IDisposable
{
    private const int GiayToiDa = 8;

    private readonly GiongNoiDichVu _dv;
    private readonly INhatKyLenhService _nhatKy;
    private readonly NguoiDungPhien _nguoi;
    private readonly System.Timers.Timer _dongHo = new(200);
    private DateTime _lucBatDauGhi;

    public ObservableCollection<TinNhanGiongNoi> TinNhan { get; } = [];

    [ObservableProperty] private TrangThaiMic _trangThai;
    [ObservableProperty] private float _mucAmThanh;
    [ObservableProperty] private int _soGiayDaGhi;
    [ObservableProperty] private string? _loiMic;

    public bool CoModel => _dv.NhanDang.CoModel;

    // Banner vang khi mat ESP32 (GN33): lenh bat/tat giong nói tam khoa, cau hoi cam bien van tra loi
    public DaiNoiEsp32 Dai { get; } = new();
    public bool MatEsp32 => !_dv.Mqtt.Esp32Online;
    private bool _lanDauCapNhat = true;

    public GiongNoiViewModel(
        GiongNoiDichVu dv, INhatKyLenhService nhatKy, IPhienDangNhap phien, ILogger<GiongNoiViewModel> logger)
        : base(logger)
    {
        _dv = dv;
        _nhatKy = nhatKy;
        _nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở màn Giọng nói khi chưa đăng nhập");

        _dv.GhiAm.MucAmThanhDoi += KhiMucAmThanhDoi;
        _dv.GhiAm.TuDongDung += KhiTuDongDung;
        _dv.Mqtt.TrangThaiDoi += KhiTrangThaiDoi;
        _dongHo.Elapsed += (_, _) => CapNhatSoGiay();

        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
        CapNhatKetNoi();
    }

    private void KhiTrangThaiDoi(object? sender, EventArgs e) =>
        Application.Current?.Dispatcher.InvokeAsync(CapNhatKetNoi);

    private void CapNhatKetNoi()
    {
        bool online = _dv.Mqtt.Esp32Online;
        string luc = DateTime.Now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        string khoa = _dv.DieuPhoi.CheDoMock
            ? "Chế độ mock: lệnh bật tắt bằng giọng nói vẫn gửi lên broker"
            : "Lệnh bật tắt bằng giọng nói tạm khóa";
        Dai.Cap(online, $" · trạng thái cập nhật lúc {luc}. {khoa}; câu hỏi môi trường trả lời bằng số đo gần nhất.", _lanDauCapNhat);
        _lanDauCapNhat = false;
        OnPropertyChanged(nameof(MatEsp32));
    }

    [RelayCommand]
    private void BatDauGhi()
    {
        if (TrangThai != TrangThaiMic.Ranh) return;
        try
        {
            _dv.GhiAm.BatDau();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "GiongNoiViewModel: Không bật được micro");
            TrangThai = TrangThaiMic.KhongCoMic;
            LoiMic = "Không bật được micro, kiểm tra quyền truy cập hoặc micro đang được ứng dụng khác dùng";
            return;
        }
        _lucBatDauGhi = DateTime.Now;
        SoGiayDaGhi = 0;
        TrangThai = TrangThaiMic.DangGhi;
        _dongHo.Start();
    }

    [RelayCommand]
    private Task DungGhiAsync() => TrangThai == TrangThaiMic.DangGhi ? XuLyMauThanhAsync() : Task.CompletedTask;

    // Nut mic: bam de bat dau, bam lai de dung va gui (khong dung press-and-hold vi khong co thu vien Behaviors)
    [RelayCommand]
    private Task BamMicAsync()
    {
        if (TrangThai == TrangThaiMic.Ranh) { BatDauGhi(); return Task.CompletedTask; }
        return DungGhiAsync();
    }

    [RelayCommand]
    private void ThuLai()
    {
        LoiMic = null;
        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
        if (TrangThai == TrangThaiMic.KhongCoMic) LoiMic = "Không tìm thấy micro, kiểm tra lại thiết bị";
    }

    private async void KhiTuDongDung(object? sender, float[] mauThanh)
    {
        await Application.Current.Dispatcher.InvokeAsync(async () => await XuLyMauThanhAsync(mauThanh));
    }

    private Task XuLyMauThanhAsync() => XuLyMauThanhAsync(null);

    private async Task XuLyMauThanhAsync(float[]? mauThanhCoSan)
    {
        _dongHo.Stop();
        var mauThanh = mauThanhCoSan ?? await _dv.GhiAm.DungLaiAsync();
        TrangThai = TrangThaiMic.DangXuLy;

        await ChayAsync(async () =>
        {
            string? cau = await _dv.NhanDang.ChuyenThanhChuAsync(mauThanh);
            if (string.IsNullOrWhiteSpace(cau))
            {
                ThemTinNhan(new TinNhanGiongNoi(false, "Không nghe rõ, bạn thử nói lại nhé", LoaiTinNhanGiongNoi.KhongHieu));
                return;
            }

            TinNhan.Add(new TinNhanGiongNoi(true, cau, LoaiTinNhanGiongNoi.NguoiDung));
            var lenh = HieuLenh.Hieu(cau);
            await XuLyLenhAsync(lenh);
        }, "Không xử lý được câu nói, vui lòng thử lại.");

        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
    }

    private async Task XuLyLenhAsync(LenhGiongNoi? lenh)
    {
        if (lenh is null)
        {
            ThemTinNhan(new TinNhanGiongNoi(false, "Chưa hiểu lệnh này, bạn thử nói lại theo mẫu bên phải",
                LoaiTinNhanGiongNoi.KhongHieu));
            return;
        }

        switch (lenh.HanhDong)
        {
            case HanhDongGiongNoi.TuChoiMoCua:
                await GhiTuChoiMoCuaAsync();
                ThemTinNhan(new TinNhanGiongNoi(false, "Giọng nói không thể mở cửa, bạn dùng khuôn mặt hoặc keypad",
                    LoaiTinNhanGiongNoi.TuChoiCua));
                return;
            case HanhDongGiongNoi.HoiCamBien:
                ThemTinNhan(TraLoiCamBien(lenh.CamBien!.Value));
                return;
            default:
                await XuLyBatTatAsync(lenh);
                return;
        }
    }

    private async Task XuLyBatTatAsync(LenhGiongNoi lenh)
    {
        if (!_dv.Mqtt.Esp32Online && !_dv.DieuPhoi.CheDoMock)
        {
            ThemTinNhan(new TinNhanGiongNoi(false, "Mất kết nối tới ESP32, chưa gửi được lệnh",
                LoaiTinNhanGiongNoi.Esp32MatKetNoi));
            return;
        }

        var thietBi = lenh.TatCaDen
            ? new[] { ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang }
            : lenh.ThietBi is { } tb ? [tb] : [];

        if (thietBi.Length == 0)
        {
            ThemTinNhan(new TinNhanGiongNoi(false, "Chưa hiểu lệnh này, bạn thử nói lại theo mẫu bên phải",
                LoaiTinNhanGiongNoi.KhongHieu));
            return;
        }

        bool bat = lenh.HanhDong == HanhDongGiongNoi.Bat;
        var ketQua = KetQuaDieuKhien.DaGui;
        foreach (var mot in thietBi)
        {
            var yeuCau = new YeuCauDieuKhien(_nguoi.Id, _nguoi.TenDangNhap, _nguoi.VaiTro, mot, bat, NguonLenh.Voice);
            var kq = await _dv.DieuPhoi.DieuKhienAsync(yeuCau);
            if (kq != KetQuaDieuKhien.DaGui) ketQua = kq;
        }

        ThemTinNhan(ketQua switch
        {
            KetQuaDieuKhien.DaGui => new TinNhanGiongNoi(false, bat ? "Đã bật" : "Đã tắt", LoaiTinNhanGiongNoi.ThanhCong,
                [.. thietBi.Select(TenThietBi)]),
            KetQuaDieuKhien.KhongCoQuyen => new TinNhanGiongNoi(false, "Bạn chưa được cấp quyền điều khiển thiết bị này",
                LoaiTinNhanGiongNoi.KhongHieu),
            KetQuaDieuKhien.QuatBiKhoa => new TinNhanGiongNoi(false, "Gas đang cảnh báo, quạt giữ bật cho đến khi an toàn",
                LoaiTinNhanGiongNoi.KhongHieu),
            _ => new TinNhanGiongNoi(false, "Mất kết nối tới ESP32, chưa gửi được lệnh", LoaiTinNhanGiongNoi.Esp32MatKetNoi),
        });
    }

    private TinNhanGiongNoi TraLoiCamBien(CamBienHoi camBien)
    {
        var mt = _dv.Mqtt.MoiTruongCuoi;
        if (mt is null)
            return new TinNhanGiongNoi(false, "Chưa có dữ liệu cảm biến", LoaiTinNhanGiongNoi.TraLoiCamBien);

        string noiDung = camBien switch
        {
            CamBienHoi.NhietDo => $"Nhiệt độ hiện tại {mt.NhietDo:0.#} độ C",
            CamBienHoi.DoAm => $"Độ ẩm hiện tại {mt.DoAm:0.#}%",
            _ => $"Nồng độ gas {mt.Gas}, trạng thái {TenTrangThaiGas(mt.TrangThaiGas)}",
        };
        return new TinNhanGiongNoi(false, noiDung, LoaiTinNhanGiongNoi.TraLoiCamBien);
    }

    private static string TenTrangThaiGas(string trangThai) => trangThai switch
    {
        "AN_TOAN" => "an toàn",
        "CANH_BAO" => "cảnh báo",
        "THONG_GIO" => "đang thông gió",
        _ => trangThai,
    };

    private static string TenThietBi(ThietBi tb) => tb switch
    {
        ThietBi.DenPhongKhach => "Đèn phòng khách",
        ThietBi.DenPhongNgu => "Đèn phòng ngủ",
        ThietBi.DenHanhLang => "Đèn hành lang",
        ThietBi.Quat => "Quạt",
        _ => "Cửa",
    };

    private Task GhiTuChoiMoCuaAsync() => _nhatKy.GhiAsync(new NhatKyLenh
    {
        MaLenh = MaLenh.TaoMoi(),
        ThoiGianGui = DateTime.Now,
        ThoiGianPhanHoi = DateTime.Now,
        NguoiDungId = _nguoi.Id,
        Nguon = NguonLenh.Voice,
        ThietBi = ThietBi.Cua,
        Lenh = "OPEN",
        KetQua = KetQuaLenh.Chan,
        LyDo = "Giọng nói không được phép mở cửa",
    });

    private void ThemTinNhan(TinNhanGiongNoi tin) => TinNhan.Add(tin);

    private void KhiMucAmThanhDoi(object? sender, float mucMoi) =>
        Application.Current?.Dispatcher.InvokeAsync(() => MucAmThanh = mucMoi);

    private void CapNhatSoGiay()
    {
        int giay = (int)(DateTime.Now - _lucBatDauGhi).TotalSeconds;
        Application.Current?.Dispatcher.InvokeAsync(async () =>
        {
            SoGiayDaGhi = giay;
            if (giay >= GiayToiDa && TrangThai == TrangThaiMic.DangGhi) await DungGhiAsync();
        });
    }

    public void Dispose()
    {
        _dv.GhiAm.MucAmThanhDoi -= KhiMucAmThanhDoi;
        _dv.GhiAm.TuDongDung -= KhiTuDongDung;
        _dv.Mqtt.TrangThaiDoi -= KhiTrangThaiDoi;
        _dongHo.Dispose();
        Dai.Dispose();
    }
}
