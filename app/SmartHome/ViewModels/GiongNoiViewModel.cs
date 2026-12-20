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

public enum TrangThaiMic { Ranh, DangGhi, DangXuLy, DangDoc, KhongCoMic }

public sealed record TinNhanGiongNoi(bool CuaNguoiDung, string NoiDung, LoaiTinNhanGiongNoi Loai, IReadOnlyList<string>? Chip = null);

public enum LoaiTinNhanGiongNoi { NguoiDung, ThanhCong, TraLoiCamBien, KhongHieu, TuChoiCua, Esp32MatKetNoi }

public sealed record GiongNoiDichVu(
    IGhiAmService GhiAm, INhanDangGiongNoiService NhanDang, IDieuPhoiService DieuPhoi, IMqttService Mqtt, ILoaService Loa);

public sealed partial class GiongNoiViewModel : ViewModelBase, IDisposable
{
    private readonly CancellationTokenSource _dong = new();
    private readonly NguCanhGiongNoi _nguCanh = new(TimeProvider.System);
    private bool _daDong;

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

    [ObservableProperty] private bool _docPhanHoi = true;
    private Action? _dungDoc;

    partial void OnDocPhanHoiChanged(bool value)
    {
        if (!value) _dungDoc?.Invoke();
    }

    public bool CoModel => _dv.NhanDang.CoModel;

    // Banner vang khi mat ESP32 (GN33): lenh bat/tat giong nói tam khoa, cau hoi cam bien van tra loi
    public DaiNoiEsp32 Dai { get; } = new();
    public bool MatEsp32 => !_dv.Mqtt.CoThietBi;
    private bool _lanDauCapNhat = true;

    public GiongNoiViewModel(
        GiongNoiDichVu dv, INhatKyLenhService nhatKy, IPhienDangNhap phien, ILogger<GiongNoiViewModel> logger)
        : base(logger)
    {
        _dv = dv;
        _nhatKy = nhatKy;
        _nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở màn Giọng nói khi chưa đăng nhập");

        _dv.GhiAm.MucAmThanhDoi += KhiMucAmThanhDoi;
        _dv.Mqtt.TrangThaiDoi += KhiTrangThaiDoi;
        _dongHo.Elapsed += (_, _) => CapNhatSoGiay();

        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
        CapNhatKetNoi();
    }

    private void KhiTrangThaiDoi(object? sender, EventArgs e) =>
        Application.Current?.Dispatcher.InvokeAsync(CapNhatKetNoi);

    // Lan cuoi thay ESP32 online hoac gui so lieu; null khi chua tung nhan
    private DateTime? _lucThay;

    private void CapNhatKetNoi()
    {
        bool online = _dv.Mqtt.CoThietBi;
        _lucThay = online ? DateTime.Now : _lucThay ?? _dv.Mqtt.MoiTruongCuoi?.Luc;
        string khoa = _dv.DieuPhoi.CheDoMock
            ? "Chế độ mock: lệnh bật tắt bằng giọng nói vẫn gửi lên broker"
            : "Lệnh bật tắt bằng giọng nói tạm khóa";
        Dai.Cap(online, DaiNoiEsp32.ChuMat(_lucThay, $"{khoa}; câu hỏi nhiệt độ, độ ẩm, gas chưa trả lời được khi mất ESP32."), _lanDauCapNhat);
        _lanDauCapNhat = false;
        OnPropertyChanged(nameof(MatEsp32));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task BamMicAsync()
    {
        if (_daDong) return;
        if (TrangThai == TrangThaiMic.DangGhi)
        {
            _dv.GhiAm.Dung();
            return;
        }
        if (TrangThai != TrangThaiMic.Ranh) return;
        var dangHoi = _nguCanh.LayChoLuotGhi();
        if (!CoModel)
        {
            await TraLoiAsync(new(false, "Thiếu mô hình giọng nói. Kiểm tra thư mục models và cấu hình nhận dạng.",
                LoaiTinNhanGiongNoi.KhongHieu), "model");
            return;
        }
        float[] mau;
        try
        {
            _lucBatDauGhi = DateTime.Now;
            SoGiayDaGhi = 0;
            TrangThai = TrangThaiMic.DangGhi;
            _dongHo.Start();
            mau = await _dv.GhiAm.GhiAsync();
        }
        catch (Exception ex)
        {
            if (_daDong) return;
            Logger.LogError(ex, "Không ghi được âm thanh");
            await DocAsync("mic");
            TrangThai = TrangThaiMic.KhongCoMic;
            LoiMic = "Không ghi được âm thanh, kiểm tra micro và quyền truy cập";
            return;
        }
        finally
        {
            if (!_daDong) _dongHo.Stop();
        }
        if (_daDong) return;
        Logger.LogInformation("Ghi âm {Ms} ms, còn {Mau} mẫu sau lọc", (DateTime.Now - _lucBatDauGhi).TotalMilliseconds, mau.Length);
        TrangThai = TrangThaiMic.DangXuLy;
        await NhanDangAsync(mau, dangHoi);
        if (_daDong) return;
        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
    }

    private async Task NhanDangAsync(float[] mau, LenhGiongNoi? dangHoi)
    {
        await ChayAsync(async () =>
        {
            string? cau = mau.Length == 0 ? null : await _dv.NhanDang.ChuyenThanhChuAsync(mau, _dong.Token);
            if (_daDong) return;
            bool ngheDuoc = !string.IsNullOrWhiteSpace(cau);
            if (ngheDuoc) TinNhan.Add(new(true, cau!, LoaiTinNhanGiongNoi.NguoiDung));
            var lenh = HieuLenh.Hieu(cau, dangHoi);
#if DEBUG
            if (Environment.GetEnvironmentVariable("SMARTHOME_THU_MIC") == "1")
                Logger.LogInformation("Thử mic | nghe={Cau} | chờ={Cho} | hiểu={Lenh} | hỏi lại={HoiLai}",
                    cau?.ReplaceLineEndings(" "), dangHoi?.HanhDong, lenh, _nguCanh.NenHoiLai(dangHoi, lenh));
#endif
            if (_nguCanh.NenHoiLai(dangHoi, lenh)) await HoiLaiAsync(dangHoi!, laHoiLai: true);
            else if (ngheDuoc) await XuLyLenhAsync(lenh);
            else await TraLoiAsync(new(false, "Không nghe rõ, bạn thử nói lại nhé", LoaiTinNhanGiongNoi.KhongHieu), "khong_ro");
        }, "Không xử lý được câu nói, kiểm tra mô hình giọng nói rồi thử lại.");
        if (_daDong) return;
        if (Loi != null) await TraLoiAsync(new(false, Loi, LoaiTinNhanGiongNoi.KhongHieu), "loi");
    }

    [RelayCommand]
    private void ThuLai()
    {
        LoiMic = null;
        TrangThai = _dv.GhiAm.CoMicro ? TrangThaiMic.Ranh : TrangThaiMic.KhongCoMic;
        if (TrangThai == TrangThaiMic.KhongCoMic) LoiMic = "Không tìm thấy micro, kiểm tra lại thiết bị";
    }

    private async Task XuLyLenhAsync(LenhGiongNoi? lenh)
    {
        if (lenh is null)
        {
            await TraLoiAsync(new TinNhanGiongNoi(false, "Chưa hiểu lệnh này, bạn thử nói lại theo mẫu bên phải",
                LoaiTinNhanGiongNoi.KhongHieu), "khong_hieu");
            return;
        }

        switch (lenh.HanhDong)
        {
            case HanhDongGiongNoi.ThieuPhong:
            case HanhDongGiongNoi.ThieuHanhDong:
                await HoiLaiAsync(lenh);
                return;
            case HanhDongGiongNoi.Huy:
                await TraLoiAsync(new(false, "Đã hủy, không gửi lệnh nào.", LoaiTinNhanGiongNoi.KhongHieu), "da_huy");
                return;
            case HanhDongGiongNoi.NhieuLenh:
                await TraLoiAsync(new(false, "Bạn hãy nói từng lệnh bật hoặc tắt riêng nhé.", LoaiTinNhanGiongNoi.KhongHieu), "nhieu");
                return;
            case HanhDongGiongNoi.TuChoiMoCua:
                await GhiTuChoiMoCuaAsync();
                await TraLoiAsync(new TinNhanGiongNoi(false, "Giọng nói không thể mở cửa, bạn dùng khuôn mặt hoặc keypad",
                    LoaiTinNhanGiongNoi.TuChoiCua), "cua");
                return;
            case HanhDongGiongNoi.ChuaHoTro:
                await TraLoiAsync(new(false, "Vị trí này chưa có trong hệ thống. Bạn có thể chọn phòng khách, phòng ngủ hoặc hành lang.",
                    LoaiTinNhanGiongNoi.KhongHieu), "chua_ho_tro");
                return;
            case HanhDongGiongNoi.HoiTrangThai:
                await TraLoiTrangThaiAsync(lenh.ThietBi!.Value);
                return;
            case HanhDongGiongNoi.HoiCamBien:
                var mt = MatEsp32 || !(_dv.Mqtt.DaKetNoi || _dv.Mqtt.QuaUsb) ? null : _dv.Mqtt.MoiTruongCuoi;
                if (mt != null && (DateTime.Now - mt.Luc).TotalSeconds is < 0 or > 12) mt = null;
                var loai = lenh.CamBien!.Value;
                await TraLoiAsync(TraLoiCamBien(loai, mt), CauDoc.CamBien(loai, mt, !MatEsp32));
                return;
            case HanhDongGiongNoi.Bat:
            case HanhDongGiongNoi.Tat:
                await XuLyBatTatAsync(lenh);
                return;
        }
    }

    private Task TraLoiTrangThaiAsync(ThietBi tb)
    {
        bool? bat = !MatEsp32 && (_dv.Mqtt.DaKetNoi || _dv.Mqtt.QuaUsb) ? _dv.Mqtt.TrangThaiTuEsp32(tb) : null;
        string ten = TenThietBi(tb);
        var (chu, am) = bat switch
        {
            true => ($"{ten} đang bật theo cập nhật gần nhất từ ESP32.", "trang_thai_bat"),
            false => ($"{ten} đang tắt theo cập nhật gần nhất từ ESP32.", "trang_thai_tat"),
            null => ($"Chưa có thông tin trạng thái của {ten.ToLowerInvariant()} từ ESP32.", "chua_ro_trang_thai"),
        };
        return TraLoiAsync(new(false, chu, LoaiTinNhanGiongNoi.TraLoiCamBien), am);
    }

    private TinNhanGiongNoi TraLoiCamBien(CamBienHoi camBien, MoiTruong? mt)
    {
        if (mt is null)
            return new TinNhanGiongNoi(false, MatEsp32
                ? "Chưa có dữ liệu cảm biến vì ESP32 đang mất kết nối"
                : "Chưa có dữ liệu cảm biến", LoaiTinNhanGiongNoi.TraLoiCamBien);

        string luc = "hiện tại";
        string noiDung = camBien switch
        {
            CamBienHoi.NhietDo => $"Nhiệt độ {luc} {mt.NhietDo:0.#} độ C",
            CamBienHoi.DoAm => $"Độ ẩm {luc} {mt.DoAm:0.#}%",
            _ => $"Nồng độ gas {luc} {mt.Gas}, trạng thái {TenTrangThaiGas(mt.TrangThaiGas)}",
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

    private async Task TraLoiAsync(TinNhanGiongNoi tin, params string[] doan)
    {
        if (_daDong) return;
        TinNhan.Add(tin);
#if DEBUG
        if (Environment.GetEnvironmentVariable("SMARTHOME_THU_MIC") == "1")
            Logger.LogInformation("Thử mic | phản hồi={Tin}", tin.NoiDung);
#endif
        await DocAsync(doan);
    }

    private async Task DocAsync(params string[] doan)
    {
        if (_daDong || !DocPhanHoi) return;
        var truoc = TrangThai;
        using var phat = CancellationTokenSource.CreateLinkedTokenSource(_dong.Token);
        _dungDoc = phat.Cancel;
        TrangThai = TrangThaiMic.DangDoc;
        try { await _dv.Loa.PhatAsync(doan, phat.Token); }
        finally
        {
            _dungDoc = null;
            if (!_daDong) TrangThai = truoc;
        }
    }

    private void KhiMucAmThanhDoi(object? sender, float mucMoi) =>
        Application.Current?.Dispatcher.InvokeAsync(() => MucAmThanh = mucMoi);

    private void CapNhatSoGiay()
    {
        int giay = (int)(DateTime.Now - _lucBatDauGhi).TotalSeconds;
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            SoGiayDaGhi = giay;
            if (!_daDong && TrangThai == TrangThaiMic.DangGhi && (DateTime.Now - _lucBatDauGhi).TotalSeconds >= 8) _dv.GhiAm.Dung();
        });
    }

    public void Dispose()
    {
        if (_daDong) return;
        _daDong = true;
        _nguCanh.Xoa();
        _dong.Cancel();
        _dong.Dispose();
        if (TrangThai == TrangThaiMic.DangGhi) _dv.GhiAm.Dung();
        _dv.GhiAm.MucAmThanhDoi -= KhiMucAmThanhDoi;
        _dv.Mqtt.TrangThaiDoi -= KhiTrangThaiDoi;
        _dongHo.Dispose();
        Dai.Dispose();
    }
}
