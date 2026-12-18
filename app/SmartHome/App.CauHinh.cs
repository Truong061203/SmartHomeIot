using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.CauHinh;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Interfaces;

namespace SmartHome;

// Doc appsettings.json luc mo app va dang ky cau hinh dang chay. TheoDoiCauHinh sua cac doi tuong nay khi file doi.
public partial class App
{
    // Muc log toi thieu, TheoDoiCauHinh doi khi dang chay
    private readonly LoggingLevelSwitch _mucLog = new();

    // JSON hong luc mo app: chay bang mac dinh thay vi khong mo duoc app
    private static (IConfiguration CauHinh, string? Loi) DocFileCauHinh()
    {
        string duongDan = DuongDanCauHinh.Lay();
        try
        {
            return (new ConfigurationBuilder().AddJsonFile(duongDan, optional: false).Build(), null);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or FormatException)
        {
            return (new ConfigurationBuilder().Build(), $"{duongDan}: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    private LoggerConfiguration TaoCauHinhLog(CauHinhDoc doc)
    {
        _mucLog.MinimumLevel = Enum.Parse<LogEventLevel>(doc.Chung.MucLog);
        var cauHinhLog = new LoggerConfiguration().MinimumLevel.ControlledBy(_mucLog);
        foreach (var (nguon, muc) in doc.MucLogRieng) cauHinhLog.MinimumLevel.Override(nguon, muc);
        return cauHinhLog;
    }

    private static void GhiLoiCauHinh(CauHinhDoc doc, string? loiDocFile)
    {
        if (loiDocFile is not null)
            TheoSuKien(SuKienLog.NapCauHinh).Warning("Không đọc được appsettings.json, chạy bằng giá trị mặc định vì: {Loi}", loiDocFile);
        foreach (var loi in doc.Loi)
            TheoSuKien(SuKienLog.NapCauHinh).Warning(TheoDoiCauHinh.MauLoi, loi.Khoa, loi.GiaTri, loi.ChoPhep, loi.MacDinh);
    }

    // Moi service nhan cung mot doi tuong cau hinh va doc gia tri moi lan dung, nen chep gia tri moi vao la ap dung ngay
    private void DangKyCauHinh(IServiceCollection services, CauHinhDoc doc)
    {
        // Gia tri Admin da luu o man Cai dat ghi de len appsettings.json
        services.AddSingleton(sp =>
        {
            sp.GetRequiredService<ICaiDatService>().Doc().ThamSo?.ApDung(doc.NhanDien, doc.Camera);
            return doc;
        });
        services.AddSingleton<IOptions<CauHinhNhanDien>>(sp => Options.Create(sp.GetRequiredService<CauHinhDoc>().NhanDien));
        services.AddSingleton<IOptions<CauHinhCamera>>(sp => Options.Create(sp.GetRequiredService<CauHinhDoc>().Camera));
        services.AddSingleton<IOptions<CauHinhMqtt>>(sp => Options.Create(sp.GetRequiredService<CauHinhDoc>().Mqtt));
        services.AddSingleton<IOptions<CauHinhKhoaMatKhau>>(sp => Options.Create(sp.GetRequiredService<CauHinhDoc>().KhoaMatKhau));
        services.AddSingleton(sp =>
        {
            var d = sp.GetRequiredService<CauHinhDoc>();
            return new DieuPhoiCauHinh(() => TimeSpan.FromMilliseconds(d.Mqtt.ChoPhanHoiMs),
                () => TimeSpan.FromSeconds(d.NhanDien.ChoGiay), () => d.Chung.CheDoMock);
        });
        services.AddSingleton(_mucLog);
        services.AddHostedService<TheoDoiCauHinh>();
    }
}
