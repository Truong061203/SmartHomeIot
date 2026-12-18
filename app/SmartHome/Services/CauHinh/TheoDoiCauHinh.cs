using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog.Core;
using Serilog.Events;
using SmartHome.Helpers;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Mqtt;

namespace SmartHome.Services.CauHinh;

// Luu appsettings.json (Ctrl+S) thi doc lai va ap dung ngay. Truong sai dung mac dinh, JSON hong thi giu cau hinh dang chay.
// Gia tri man Cai dat (data/settings.json) van ghi de len file nay.
public sealed class TheoDoiCauHinh : IHostedService, IDisposable
{
    public const string MauLoi =
        "Giá trị {Khoa} = \"{GiaTri}\" trong appsettings.json không hợp lệ (cho phép {ChoPhep}), dùng mặc định {MacDinh}";

    // Trinh soan thao ghi file nhieu lan lien tiep: cho yen 0,5 s roi moi doc
    private static readonly TimeSpan ChoGhiXong = TimeSpan.FromMilliseconds(500);

    private readonly CauHinhDoc _dangChay;
    private readonly LoggingLevelSwitch _mucLog;
    private readonly ICaiDatService _caiDat;
    private readonly MqttService _mqtt;
    private readonly ILogger<TheoDoiCauHinh> _logger;
    private readonly string _duongDan = DuongDanCauHinh.Lay();
    private readonly Lock _khoa = new();
    private CauHinhDoc _lanTruoc;
    private FileSystemWatcher? _theoDoi;
    private CancellationTokenSource? _cho;

    public TheoDoiCauHinh(CauHinhDoc dangChay, LoggingLevelSwitch mucLog, ICaiDatService caiDat, MqttService mqtt,
        ILogger<TheoDoiCauHinh> logger)
    {
        (_dangChay, _mucLog, _caiDat, _mqtt, _logger) = (dangChay, mucLog, caiDat, mqtt, logger);
        _lanTruoc = DocCauHinh.Doc(DocFile() ?? new ConfigurationBuilder().Build());
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _theoDoi = new FileSystemWatcher(Path.GetDirectoryName(_duongDan)!, DuongDanCauHinh.TenFile)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        // VS Code, Notepad++ co the ghi file tam roi doi ten nen nghe ca Created/Renamed
        _theoDoi.Changed += KhiFileDoi;
        _theoDoi.Created += KhiFileDoi;
        _theoDoi.Renamed += KhiFileDoi;
        _theoDoi.EnableRaisingEvents = true;
        _logger.LogInformation(SuKienLog.NapCauHinh, "Theo dõi {File}, lưu file là áp dụng ngay", _duongDan);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (_theoDoi is not null) _theoDoi.EnableRaisingEvents = false;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _theoDoi?.Dispose();
        _cho?.Cancel();
        _cho?.Dispose();
    }

    private void KhiFileDoi(object? sender, FileSystemEventArgs e)
    {
        lock (_khoa)
        {
            _cho?.Cancel();
            _cho?.Dispose();
            _cho = new CancellationTokenSource();
            _ = NapSauAsync(_cho.Token);
        }
    }

    private async Task NapSauAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(ChoGhiXong, ct);
            var cauHinh = await DocFileCoThuLaiAsync(ct);
            if (cauHinh is null) return;
            if (ApDung(cauHinh)) await _mqtt.KetNoiLaiAsync();
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Có lần lưu mới hơn, bỏ lần nạp này");
        }
    }

    // File dang bi trinh soan thao giu (IOException) thi thu lai vai lan
    private async Task<IConfiguration?> DocFileCoThuLaiAsync(CancellationToken ct)
    {
        for (int lan = 1; ; lan++)
        {
            try
            {
                return new ConfigurationBuilder().AddJsonFile(_duongDan, optional: false).Build();
            }
            catch (IOException) when (lan < 3)
            {
                await Task.Delay(300, ct);
            }
            catch (Exception ex) when (LaLoiDocFile(ex))
            {
                GhiKhongDocDuoc(ex);
                return null;
            }
        }
    }

    // null khi file hong hoac khong doc duoc; ghi canh bao va giu cau hinh dang chay
    private IConfiguration? DocFile()
    {
        try
        {
            return new ConfigurationBuilder().AddJsonFile(_duongDan, optional: false).Build();
        }
        catch (Exception ex) when (LaLoiDocFile(ex))
        {
            GhiKhongDocDuoc(ex);
            return null;
        }
    }

    // JSON hong nem InvalidDataException (khong phai IOException)
    private static bool LaLoiDocFile(Exception ex) => ex is InvalidDataException or IOException or FormatException;

    private void GhiKhongDocDuoc(Exception ex) =>
        _logger.LogWarning(SuKienLog.NapCauHinh, "Không đọc được {File}, giữ cấu hình đang chạy vì: {Loi}",
            _duongDan, ex.InnerException?.Message ?? ex.Message);

    // Tra true neu dia chi broker doi, can noi lai MQTT
    private bool ApDung(IConfiguration cauHinh)
    {
        lock (_khoa)
        {
            var moi = DocCauHinh.Doc(cauHinh);
            foreach (var loi in moi.Loi)
                _logger.LogWarning(SuKienLog.NapCauHinh, MauLoi, loi.Khoa, loi.GiaTri, loi.ChoPhep, loi.MacDinh);
            foreach (string khoa in DocCauHinh.CanMoLai(_lanTruoc, moi))
                _logger.LogWarning(SuKienLog.NapCauHinh, "Đã đổi {Khoa} trong appsettings.json, cần mở lại app mới có tác dụng", khoa);
            _lanTruoc = moi;

            var apDung = DocCauHinh.Doc(cauHinh);
            GiuTruongDocLucMoApp(apDung);
            _caiDat.Doc().ThamSo?.ApDung(apDung.NhanDien, apDung.Camera);
            bool doiBroker = DocCauHinh.DoiBroker(_dangChay.Mqtt, apDung.Mqtt);
            DocCauHinh.Chep(apDung.NhanDien, _dangChay.NhanDien);
            DocCauHinh.Chep(apDung.Camera, _dangChay.Camera);
            DocCauHinh.Chep(apDung.Mqtt, _dangChay.Mqtt);
            DocCauHinh.Chep(apDung.KhoaMatKhau, _dangChay.KhoaMatKhau);
            DocCauHinh.Chep(apDung.Chung, _dangChay.Chung);
            _mucLog.MinimumLevel = Enum.Parse<LogEventLevel>(apDung.Chung.MucLog);

            _logger.LogInformation(SuKienLog.NapCauHinh,
                "Đã nạp lại appsettings.json: {SoLoi} giá trị sai dùng mặc định, mức log {MucLog}, chế độ mock {Mock}",
                moi.Loi.Count, apDung.Chung.MucLog, apDung.Chung.CheDoMock);
            return doiBroker;
        }
    }

    // Cac truong nay chi doc luc mo app (model ONNX, thu muc du lieu, dang nhap): giu gia tri dang chay
    private void GiuTruongDocLucMoApp(CauHinhDoc moi)
    {
        moi.NhanDien.SoLuong = _dangChay.NhanDien.SoLuong;
        moi.NhanDien.LuuAnhCanMat = _dangChay.NhanDien.LuuAnhCanMat;
        moi.Chung.BoQuaDangNhap = _dangChay.Chung.BoQuaDangNhap;
        moi.Chung.ThuMucGoc = _dangChay.Chung.ThuMucGoc;
    }
}
