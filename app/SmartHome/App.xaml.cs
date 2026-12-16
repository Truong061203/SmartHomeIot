using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services;
using SmartHome.Services.Data;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Blynk;
using SmartHome.Services.Mqtt;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.Services.Vision;
using SmartHome.Services.Voice;
using SmartHome.ViewModels;
using SmartHome.Views;

namespace SmartHome;

// Diem khoi dong: dung DI container (Generic Host), gan Serilog ghi file (2 file app-/loi- co khung
// theo lan chay), bat loi toan cuc, roi mo cua so chinh.
public partial class App : Application
{
    private const string MauDong =
        "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {MaSuKien}{SourceContext}{MaLenhHienThi}: {Message:lj}{NewLine}{Exception}";

    private const string TenFileCsdl = "smarthome.db";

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

            await MoCsdlAsync(_host.Services, thuMucDuLieu);
            await _host.StartAsync();

            TheoSuKien(SuKienLog.KhoiDong).Information("Khởi động xong, lần chạy #{LanChay}", _lanChay);
            _host.Services.GetRequiredService<IPhienDangNhap>().ThayDoi += KhiPhienThayDoi;
            if (!cauHinh.GetValue<bool>("BoQuaDangNhap") || !await VaoThangAdminAsync())
                await MoCuaSoDangNhapAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Khong khoi dong duoc app");
            MessageBox.Show("Không khởi động được ứng dụng. Chi tiết đã ghi vào file log.",
                "SmartHome", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    // Dang nhap -> mo Shell; dang xuat (phien null) -> ve cua so dang nhap.
    // Loi o day do bo bat loi toan cuc (DispatcherUnhandledException) ghi log.
    private async void KhiPhienThayDoi(object? sender, EventArgs e)
    {
        var phien = (IPhienDangNhap)sender!;
        if (phien.HienTai is null) await MoCuaSoDangNhapAsync();
        else DoiCuaSoChinh(Services.GetRequiredService<ShellWindow>());
    }

    // Tam an man dang nhap khi dang lam phan khac: vao Shell bang admin dau tien.
    // Chua co admin thi tra false de van mo man dang nhap (tao admin lan dau).
    private static async Task<bool> VaoThangAdminAsync()
    {
        var admin = await Services.GetRequiredService<ITaiKhoanService>().LayAdminDauTienAsync();
        if (admin is null) return false;
        Log.Information("Bỏ qua đăng nhập (BoQuaDangNhap = true), vào bằng {TenDangNhap}", admin.TenDangNhap);
        Services.GetRequiredService<IPhienDangNhap>().Dat(admin);
        return true;
    }

    private async Task MoCuaSoDangNhapAsync()
    {
        var cuaSo = Services.GetRequiredService<DangNhapWindow>();
        await ((DangNhapViewModel)cuaSo.DataContext).KhoiTaoAsync();
        DoiCuaSoChinh(cuaSo);
    }

    // Gan MainWindow moi truoc khi dong cua so cu, de OnMainWindowClose khong tat app.
    // WPF tu gan cua so dau tien duoc tao lam MainWindow nen cu co the chinh la moi.
    private void DoiCuaSoChinh(Window moi)
    {
        var cu = MainWindow;
        MainWindow = moi;
        moi.Show();
        if (cu != moi) cu?.Close();
    }

    // Tao file CSDL va cac bang neu chua co (khong dung migration)
    private static async Task MoCsdlAsync(IServiceProvider services, string thuMucDuLieu)
    {
        var factory = services.GetRequiredService<IDbContextFactory<SmartHomeDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        Log.Information("Đã mở CSDL");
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
        string duongDanCsdl = Path.Combine(ThuMucDuLieu.Lay(context.Configuration), TenFileCsdl);
        services.AddDbContextFactory<SmartHomeDbContext>(o => o.UseSqlite($"Data Source={duongDanCsdl}"));
        services.AddSingleton<ITaiKhoanService, TaiKhoanService>();
        services.AddSingleton<IChongDoanMatKhau, ChongDoanMatKhau>();
        services.AddSingleton<IPhienDangNhap, PhienDangNhap>();
        services.AddSingleton<ICaiDatService, CaiDatService>();
        services.AddOptions<CauHinhCamera>().Bind(context.Configuration.GetSection("Camera"));
        services.AddOptions<CauHinhNhanDien>().Bind(context.Configuration.GetSection("NhanDien"));
        // Gia tri Admin da luu o man Cai dat ghi de len appsettings.json
        services.AddOptions<CauHinhNhanDien>().PostConfigure<ICaiDatService, IOptions<CauHinhCamera>>((nd, cd, cam) =>
            cd.Doc().ThamSo?.ApDung(nd, cam.Value));
        services.AddSingleton<ICameraService, CameraService>();
        services.AddSingleton<DanhSachCameraService>();
        services.AddSingleton<IDanhSachCameraService>(sp => sp.GetRequiredService<DanhSachCameraService>());
        services.AddHostedService(sp => sp.GetRequiredService<DanhSachCameraService>());
        services.AddSingleton<INguonCameraService, NguonCameraService>();
        services.AddTransient<ThamSoCameraViewModel>();
        services.AddSingleton<IPhatHienMatService, PhatHienMatService>();
        services.AddSingleton<IEmbeddingService, EmbeddingService>();
        services.AddSingleton<NhanDienService>();
        services.AddSingleton<INhanDienService>(sp => sp.GetRequiredService<NhanDienService>());
        services.AddHostedService(sp => sp.GetRequiredService<NhanDienService>());
        services.AddSingleton<IDialogService, DialogService>();
        // Camera rieng cho khung xem truoc trong hop Them/Sua; hop tu DisposeAsync khi dong
        services.AddTransient<Func<ICameraService>>(sp => () => ActivatorUtilities.CreateInstance<CameraService>(sp));
        services.AddTransient<Func<ThamSoHopCamera, ThemSuaCameraViewModel>>(sp =>
            thamSo => ActivatorUtilities.CreateInstance<ThemSuaCameraViewModel>(sp, thamSo));
        // Tao trang bang ActivatorUtilities de DI khong giu trang cu den luc tat app; Shell tu Dispose khi doi trang
        services.AddTransient<Func<CameraViewModel>>(sp => () => ActivatorUtilities.CreateInstance<CameraViewModel>(sp));
        services.AddTransient<Func<ThamSoHopThanhVien, ThemSuaThanhVienViewModel>>(sp =>
            thamSo => ActivatorUtilities.CreateInstance<ThemSuaThanhVienViewModel>(sp, thamSo));
        services.AddSingleton<IKhuonMatService, KhuonMatService>();
        services.AddSingleton<IRaVaoService, RaVaoService>();
        services.Configure<CauHinhKhoaMatKhau>(context.Configuration.GetSection("KhoaMatKhau"));
        services.Configure<CauHinhMqtt>(context.Configuration.GetSection("Mqtt"));
        services.AddSingleton<MqttService>();
        services.AddSingleton<IMqttService>(sp => sp.GetRequiredService<MqttService>());
        services.AddHostedService(sp => sp.GetRequiredService<MqttService>());
        services.AddSingleton<BlynkService>();
        services.AddSingleton<IBlynkService>(sp => sp.GetRequiredService<BlynkService>());
        services.AddHostedService(sp => sp.GetRequiredService<BlynkService>());
        services.AddSingleton(sp => new DieuPhoiCauHinh(
            TimeSpan.FromMilliseconds(sp.GetRequiredService<IOptions<CauHinhMqtt>>().Value.ChoPhanHoiMs),
            () =>
            {
                var nd = sp.GetRequiredService<IOptions<CauHinhNhanDien>>().Value;
                return TimeSpan.FromSeconds(nd.ChoGiay);
            },
            context.Configuration.GetValue<bool>("DieuPhoi:CheDoMock")));
        services.AddSingleton<INhatKyLenhService, NhatKyLenhService>();
        services.AddSingleton<ILichSuService, LichSuService>();
        services.AddSingleton<IDieuPhoiService, DieuPhoiService>();
        services.AddTransient(sp => new NguonXemTruoc(sp.GetRequiredService<IDanhSachCameraService>(),
            sp.GetRequiredService<ICameraService>(), sp.GetRequiredService<Func<ICameraService>>(),
            sp.GetRequiredService<INguonCameraService>()));
        services.AddTransient<Func<ThanhVien, DangKyAnhViewModel>>(sp =>
            tv => ActivatorUtilities.CreateInstance<DangKyAnhViewModel>(sp, tv));
        services.AddTransient<Func<ThanhVienViewModel>>(sp => () => ActivatorUtilities.CreateInstance<ThanhVienViewModel>(sp));
        services.AddTransient<ThietBiCuaDichVu>();
        services.AddTransient<Func<LichSuViewModel>>(sp => () => ActivatorUtilities.CreateInstance<LichSuViewModel>(sp));
        services.AddTransient(sp => new CacTrangShell(
            sp.GetRequiredService<Func<CameraViewModel>>(), sp.GetRequiredService<Func<TongQuanViewModel>>(),
            sp.GetRequiredService<Func<ThanhVienViewModel>>(),
            sp.GetRequiredService<Func<ThietBiCuaViewModel>>(), sp.GetRequiredService<Func<LichSuViewModel>>(),
            sp.GetRequiredService<Func<CaiDatViewModel>>(), sp.GetRequiredService<Func<KetNoiViewModel>>(),
            sp.GetRequiredService<Func<GiongNoiViewModel>>()));
        services.AddTransient<Func<TongQuanViewModel>>(sp => () => ActivatorUtilities.CreateInstance<TongQuanViewModel>(sp));
        services.AddTransient<Func<KetNoiViewModel>>(sp => () => ActivatorUtilities.CreateInstance<KetNoiViewModel>(sp));
        services.AddTransient<Func<CaiDatViewModel>>(sp => () => ActivatorUtilities.CreateInstance<CaiDatViewModel>(sp));
        services.AddSingleton<IGhiAmService, GhiAmService>();
        services.AddSingleton<INhanDangGiongNoiService, NhanDangGiongNoiService>();
        services.AddTransient(sp => new GiongNoiDichVu(
            sp.GetRequiredService<IGhiAmService>(), sp.GetRequiredService<INhanDangGiongNoiService>(),
            sp.GetRequiredService<IDieuPhoiService>(), sp.GetRequiredService<IMqttService>()));
        services.AddTransient<Func<GiongNoiViewModel>>(sp => () => ActivatorUtilities.CreateInstance<GiongNoiViewModel>(sp));
        services.AddTransient<ThongTinDuLieu>();
        services.AddTransient<Func<DoiPinViewModel>>(sp => () => ActivatorUtilities.CreateInstance<DoiPinViewModel>(sp));
        services.AddTransient<Func<ThietBiCuaViewModel>>(sp => () => ActivatorUtilities.CreateInstance<ThietBiCuaViewModel>(sp));
        services.AddTransient<KioskCua>();
        services.AddTransient<Func<KioskViewModel>>(sp => () => ActivatorUtilities.CreateInstance<KioskViewModel>(sp));
        // Cua so da dong khong mo lai duoc nen moi lan dang nhap/dang xuat tao cua so moi (Transient).
        // Shell tu Dispose ViewModel khi dong de tat trang dang mo (camera).
        services.AddTransient<DangNhapViewModel>();
        services.AddTransient(sp => new DangNhapWindow { DataContext = sp.GetRequiredService<DangNhapViewModel>() });
        // ShellViewModel la IDisposable: tao bang ActivatorUtilities de DI khong giu lai den luc tat app
        services.AddTransient(sp =>
        {
            var vm = ActivatorUtilities.CreateInstance<ShellViewModel>(sp);
            var cuaSo = new ShellWindow { DataContext = vm };
            cuaSo.Closed += (_, _) => vm.Dispose();
            return cuaSo;
        });
    }

    // Tat dong bo: OnExit async void se tra ve ngay o await dau, phan don dep phia sau khong con thread UI de chay
    // nen camera/host khong duoc dong va process treo. Chay tren thread khac de khong bi ket vao thread UI dang cho.
    protected override void OnExit(ExitEventArgs e)
    {
        TheoSuKien(SuKienLog.Tat).Information("Đang tắt app");
        try
        {
            var tatXong = Task.Run(TatHostAsync).Wait(TimeSpan.FromSeconds(10));
            if (!tatXong) Log.Warning("Tắt dịch vụ quá 10 s, bỏ qua và thoát");
        }
        catch (AggregateException ex)
        {
            // Loi luc tat khong duoc lam mat khung ket thuc log
            Log.Error(ex.Flatten(), "Tắt dịch vụ lỗi, bỏ qua và thoát");
        }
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
