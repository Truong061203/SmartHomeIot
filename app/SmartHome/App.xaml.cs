using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services;
using SmartHome.Services.Data;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Vision;
using SmartHome.ViewModels;
using SmartHome.Views;

namespace SmartHome;

// Diem khoi dong: dung DI container (Generic Host), gan Serilog ghi file (2 file app-/loi- co khung
// theo lan chay), bat loi toan cuc, roi mo cua so chinh.
public partial class App : Application
{
    private const string MauDong =
        "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {MaSuKien}{SourceContext}{MaLenhHienThi}: {Message:lj}{NewLine}{Exception}";

    private IHost? _host;
    private DateTime _thoiDiemBatDau;
    private int _lanChay;
    private string _duongDanLogApp = "";
    private string _duongDanLogLoi = "";
    private DemLoiCanhBaoSink? _demSink;
    private FileLogSink? _loiSink;

    public static IServiceProvider Services =>
        ((App)Current)._host?.Services ?? throw new InvalidOperationException("App chua khoi tao xong");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _thoiDiemBatDau = DateTime.Now;

        var cauHinh = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        string thuMucDuLieu = ThuMucDuLieu.Lay(cauHinh);
        string thuMucLog = Path.Combine(thuMucDuLieu, "logs");
        Directory.CreateDirectory(thuMucLog);

        string ngay = _thoiDiemBatDau.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        _duongDanLogApp = Path.Combine(thuMucLog, $"app-{ngay}.log");
        _duongDanLogLoi = Path.Combine(thuMucLog, $"loi-{ngay}.log");
        _lanChay = DocLanChayTiepTheo(_duongDanLogApp);

        string phienBan = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0";
        string broker = cauHinh["Mqtt:BrokerIp"] ?? "(chưa cấu hình)";
        string mucLog = cauHinh["Serilog:MinimumLevel:Default"] ?? "Information";
        string khungMo() => KhungLanChay.TaoKhungMo(_lanChay, _thoiDiemBatDau, phienBan, thuMucDuLieu, broker, mucLog);

        // File app- co khung mo ngay, ghi truoc khi Serilog mo file de khong bi ghi de.
        File.AppendAllText(_duongDanLogApp, khungMo());

        var dinhDang = new MessageTemplateTextFormatter(MauDong, CultureInfo.InvariantCulture);
        _demSink = new DemLoiCanhBaoSink();
        var appSink = new FileLogSink(_duongDanLogApp, dinhDang);
        _loiSink = new FileLogSink(_duongDanLogLoi, dinhDang, khungMo);

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(cauHinh)
            .Enrich.FromLogContext()
            .Enrich.With(new MaSuKienEnricher(), new CheBiMatEnricher())
            .WriteTo.Sink(_demSink)
            .WriteTo.Sink(appSink)
            .WriteTo.Logger(lc => lc
                .Filter.ByIncludingOnly(ev => ev.Level >= LogEventLevel.Warning)
                .WriteTo.Sink(_loiSink))
            .CreateLogger();

        GanBatLoiToanCuc();
        GhiCanhBaoThieuModel();

        try
        {
            _host = Host.CreateDefaultBuilder()
                .UseContentRoot(AppContext.BaseDirectory)
                .ConfigureAppConfiguration(c => c.AddConfiguration(cauHinh))
                .UseSerilog()
                .ConfigureServices(DangKyDichVu)
                .Build();

            await _host.StartAsync();

            TheoSuKien(SuKienLog.KhoiDong).Information("Khởi động xong, lần chạy #{LanChay}", _lanChay);
            var cuaSoChinh = _host.Services.GetRequiredService<ShellWindow>();
            MainWindow = cuaSoChinh;
            cuaSoChinh.Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Khong khoi dong duoc app");
            MessageBox.Show("Không khởi động được ứng dụng. Chi tiết đã ghi vào file log.",
                "SmartHome", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private static void GhiCanhBaoThieuModel()
    {
        var thieu = KiemTraModel.TimFileThieu();
        if (thieu.Count > 0)
            Log.Warning("Thiếu model nhận diện trong {ThuMuc}: {Files}. Nhận diện khuôn mặt bị tắt.",
                KiemTraModel.ThuMuc, string.Join(", ", thieu));
    }

    // Dang ky interface -> lop that. Cac Service/ViewModel moi them vao day.
    private static void DangKyDichVu(HostBuilderContext context, IServiceCollection services)
    {
        services.Configure<CauHinhCamera>(context.Configuration.GetSection("Camera"));
        services.Configure<CauHinhNhanDien>(context.Configuration.GetSection("NhanDien"));
        services.AddSingleton<ICaiDatService, CaiDatService>();
        services.AddSingleton<ICameraService, CameraService>();
        services.AddSingleton<DanhSachCameraService>();
        services.AddSingleton<IDanhSachCameraService>(sp => sp.GetRequiredService<DanhSachCameraService>());
        services.AddHostedService(sp => sp.GetRequiredService<DanhSachCameraService>());
        services.AddSingleton<INguonCameraService, NguonCameraService>();
        services.AddSingleton<IDialogService, DialogService>();
        // Camera rieng cho khung xem truoc trong hop Them/Sua; hop tu DisposeAsync khi dong
        services.AddTransient<Func<ICameraService>>(sp => () => ActivatorUtilities.CreateInstance<CameraService>(sp));
        services.AddTransient<Func<ThamSoHopCamera, ThemSuaCameraViewModel>>(sp =>
            thamSo => ActivatorUtilities.CreateInstance<ThemSuaCameraViewModel>(sp, thamSo));
        // Tao trang bang ActivatorUtilities de DI khong giu trang cu den luc tat app; Shell tu Dispose khi doi trang
        services.AddTransient<Func<CameraViewModel>>(sp => () => ActivatorUtilities.CreateInstance<CameraViewModel>(sp));
        services.AddTransient<Func<KioskViewModel>>(sp => () => ActivatorUtilities.CreateInstance<KioskViewModel>(sp));
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton(sp => new ShellWindow { DataContext = sp.GetRequiredService<ShellViewModel>() });
    }

    // Tat dong bo: OnExit async void se tra ve ngay o await dau, phan don dep phia sau khong con thread UI de chay
    // nen camera/host khong duoc dong va process treo. Chay tren thread khac de khong bi ket vao thread UI dang cho.
    protected override void OnExit(ExitEventArgs e)
    {
        TheoSuKien(SuKienLog.Tat).Information("Đang tắt app");
        var tatXong = Task.Run(TatHostAsync).Wait(TimeSpan.FromSeconds(10));
        if (!tatXong) Log.Warning("Tắt dịch vụ quá 10 s, bỏ qua và thoát");
        Log.CloseAndFlush();

        GhiKhungKetThuc();

        base.OnExit(e);
        // Con thread nen cua thu vien native (webcam) co the giu process; thoat han sau khi da don dep xong
        Environment.Exit(e.ApplicationExitCode);
    }

    private async Task TatHostAsync()
    {
        if (_host is null) return;
        try
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            // Service giu tai nguyen lau (camera, MQTT) chi co DisposeAsync
            if (_host is IAsyncDisposable hostAsync) await hostAsync.DisposeAsync();
            else _host.Dispose();
        }
    }

    // Ghi khung ket thuc sau khi da dong Serilog, de khong bi hai ben cung ghi mot luc.
    private void GhiKhungKetThuc()
    {
        if (string.IsNullOrEmpty(_duongDanLogApp))
        {
            return;
        }

        try
        {
            var thoiGianChay = DateTime.Now - _thoiDiemBatDau;
            string khungDong = KhungLanChay.TaoKhungDong(_lanChay, thoiGianChay, _demSink?.SoLoi ?? 0, _demSink?.SoCanhBao ?? 0);
            File.AppendAllText(_duongDanLogApp, khungDong);
            if (_loiSink?.DaGhiKhung == true)
            {
                File.AppendAllText(_duongDanLogLoi, khungDong);
            }
        }
        catch (IOException)
        {
            // Khong ghi duoc khung ket thuc thi thoi, app van tat binh thuong.
        }
    }

    // Doc file app- cua ngay hom nay (neu co) de biet day la lan chay thu may trong ngay.
    private static int DocLanChayTiepTheo(string duongDanLogApp)
    {
        try
        {
            if (!File.Exists(duongDanLogApp))
            {
                return 1;
            }

            string noiDung = File.ReadAllText(duongDanLogApp);
            int lonNhat = 0;
            foreach (Match m in Regex.Matches(noiDung, "LẦN CHẠY #(\\d+)", RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                if (int.TryParse(m.Groups[1].Value, out int so) && so > lonNhat)
                {
                    lonNhat = so;
                }
            }
            return lonNhat + 1;
        }
        catch (IOException)
        {
            return 1;
        }
    }

    // Log tinh (truoc khi co DI) gan ma su kien giong ILogger.
    private static Serilog.ILogger TheoSuKien(Microsoft.Extensions.Logging.EventId suKien) =>
        Log.ForContext("EventId", new { suKien.Id, suKien.Name }, destructureObjects: true);

    // Loi khong bat duoc: ghi log, bao nguoi dung, chay tiep neu duoc.
    private void GanBatLoiToanCuc()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            TheoSuKien(SuKienLog.LoiKhongBat).Error(e.Exception, "Loi khong bat duoc tren luong giao dien");
            MessageBox.Show("Ứng dụng gặp lỗi, chi tiết đã ghi vào file log.\n" + e.Exception.Message,
                "SmartHome", MessageBoxButton.OK, MessageBoxImage.Warning);
            e.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            TheoSuKien(SuKienLog.LoiKhongBat).Error(e.Exception, "Loi trong tac vu nen khong duoc await");
            e.SetObserved();
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            TheoSuKien(SuKienLog.LoiKhongBat).Fatal(e.ExceptionObject as Exception, "Loi nghiem trong, app se dong");
            Log.CloseAndFlush();
        };
    }
}
