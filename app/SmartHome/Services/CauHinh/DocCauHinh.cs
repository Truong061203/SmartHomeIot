using System.Globalization;
using System.IO;
using Microsoft.Extensions.Configuration;
using Serilog.Events;
using SmartHome.Models;

namespace SmartHome.Services.CauHinh;

// Mot gia tri sai trong appsettings.json va gia tri mac dinh da dung thay
public sealed record LoiCauHinh(string Khoa, string GiaTri, string ChoPhep, string MacDinh);

public sealed record CauHinhDoc(CauHinhNhanDien NhanDien, CauHinhCamera Camera, CauHinhMqtt Mqtt,
    CauHinhKhoaMatKhau KhoaMatKhau, CauHinhChung Chung, IReadOnlyList<LoiCauHinh> Loi)
{
    // Serilog:MinimumLevel:Override, chi doc luc mo app
    public IReadOnlyDictionary<string, LogEventLevel> MucLogRieng { get; init; } = new Dictionary<string, LogEventLevel>();
}

// Doc appsettings.json tung truong. Thieu truong: dung mac dinh. Sai kieu hoac ngoai khoang: dung mac dinh va ghi vao Loi,
// cac truong dung van ap dung. Mac dinh la gia tri khoi tao cua lop CauHinh..., khong ghi lai vao file.
public static class DocCauHinh
{
    public static CauHinhDoc Doc(IConfiguration c)
    {
        var d = new BoDoc(c);
        return new CauHinhDoc(DocNhanDien(d), DocCamera(d), DocMqtt(d), DocKhoa(d), DocChung(d), d.Loi)
        {
            MucLogRieng = DocMucLogRieng(c, d),
        };
    }

    // Cac truong chi doc luc mo app ma file vua doi: sua xong phai mo lai app moi co tac dung
    public static IReadOnlyList<string> CanMoLai(CauHinhDoc cu, CauHinhDoc moi)
    {
        var doi = new List<string>();
        if (cu.Chung.BoQuaDangNhap != moi.Chung.BoQuaDangNhap) doi.Add("BoQuaDangNhap");
        if (cu.Chung.ThuMucGoc != moi.Chung.ThuMucGoc) doi.Add("DuLieu:ThuMucGoc");
        if (cu.NhanDien.SoLuong != moi.NhanDien.SoLuong) doi.Add("NhanDien:SoLuong");
        if (cu.NhanDien.LuuAnhCanMat != moi.NhanDien.LuuAnhCanMat) doi.Add("NhanDien:LuuAnhCanMat");
        if (!cu.MucLogRieng.OrderBy(k => k.Key).SequenceEqual(moi.MucLogRieng.OrderBy(k => k.Key)))
            doi.Add("Serilog:MinimumLevel:Override");
        return doi;
    }

    public static bool DoiBroker(CauHinhMqtt cu, CauHinhMqtt moi) =>
        cu.BrokerIp != moi.BrokerIp || cu.Port != moi.Port || cu.ClientId != moi.ClientId;

    // Chep moi thuoc tinh doc-ghi sang doi tuong dang chay: service giu tham chieu doi tuong nay nen thay gia tri moi ngay
    public static void Chep<T>(T tu, T den) where T : class
    {
        foreach (var p in typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite))
            p.SetValue(den, p.GetValue(tu));
    }

    private static CauHinhNhanDien DocNhanDien(BoDoc d)
    {
        var x = new CauHinhNhanDien();
        x.Nguong = d.So("NhanDien:Nguong", x.Nguong, 0.05, 0.95);
        x.KhoangCachToiThieu = d.So("NhanDien:KhoangCachToiThieu", x.KhoangCachToiThieu, 0, 0.5);
        x.SoKhungLienTiep = d.SoNguyen("NhanDien:SoKhungLienTiep", x.SoKhungLienTiep, 1, 30);
        x.SoKhungNguoiLa = d.SoNguyen("NhanDien:SoKhungNguoiLa", x.SoKhungNguoiLa, 1, 100);
        x.ChoGiay = d.SoNguyen("NhanDien:ChoGiay", x.ChoGiay, 0, 600);
        x.MatNhoNhatPx = d.SoNguyen("NhanDien:MatNhoNhatPx", x.MatNhoNhatPx, 20, 1000);
        x.SoLuong = d.SoNguyen("NhanDien:SoLuong", x.SoLuong, 1, 16);
        x.NguongTrungAnh = d.So("NhanDien:NguongTrungAnh", x.NguongTrungAnh, 0.05, 0.99);
        x.LuuAnhCanMat = d.Bool("NhanDien:LuuAnhCanMat", x.LuuAnhCanMat);
        return x;
    }

    private static CauHinhCamera DocCamera(BoDoc d)
    {
        var x = new CauHinhCamera();
        x.Rong = d.SoNguyen("Camera:Rong", x.Rong, 160, 3840);
        x.Cao = d.SoNguyen("Camera:Cao", x.Cao, 120, 2160);
        x.DungMjpg = d.Bool("Camera:DungMjpg", x.DungMjpg);
        x.FpsHienThi = d.So("Camera:FpsHienThi", x.FpsHienThi, 1, 60);
        x.FpsNhanDien = d.So("Camera:FpsNhanDien", x.FpsNhanDien, 1, 30);
        return x;
    }

    private static CauHinhMqtt DocMqtt(BoDoc d)
    {
        var x = new CauHinhMqtt();
        x.BrokerIp = d.Chuoi("Mqtt:BrokerIp", x.BrokerIp, "địa chỉ IP hoặc tên máy",
            s => Uri.CheckHostName(s) != UriHostNameType.Unknown);
        x.Port = d.SoNguyen("Mqtt:Port", x.Port, 1, 65535);
        x.ClientId = d.Chuoi("Mqtt:ClientId", x.ClientId, "chuỗi không rỗng, không có khoảng trắng",
            s => s.Length > 0 && !s.Any(char.IsWhiteSpace));
        x.ChoPhanHoiMs = d.SoNguyen("Mqtt:ChoPhanHoiMs", x.ChoPhanHoiMs, 500, 30000);
        return x;
    }

    private static CauHinhKhoaMatKhau DocKhoa(BoDoc d)
    {
        var x = new CauHinhKhoaMatKhau();
        x.SoLanSaiToiDa = d.SoNguyen("KhoaMatKhau:SoLanSaiToiDa", x.SoLanSaiToiDa, 0, 20);
        x.GiayKhoa = d.SoNguyen("KhoaMatKhau:GiayKhoa", x.GiayKhoa, 1, 3600);
        return x;
    }

    private static CauHinhChung DocChung(BoDoc d)
    {
        var x = new CauHinhChung();
        x.BoQuaDangNhap = d.Bool("BoQuaDangNhap", x.BoQuaDangNhap);
        x.ThuMucGoc = d.Chuoi("DuLieu:ThuMucGoc", x.ThuMucGoc, "đường dẫn thư mục",
            s => s.Trim().Length > 0 && s.IndexOfAny(Path.GetInvalidPathChars()) < 0);
        x.CheDoMock = d.Bool("DieuPhoi:CheDoMock", x.CheDoMock);
        x.MucLog = d.Chuoi("Serilog:MinimumLevel:Default", x.MucLog, ChoPhepMucLog, s => LaMucLog(s, out _));
        LaMucLog(x.MucLog, out var muc);
        x.MucLog = muc.ToString();
        return x;
    }

    private const string ChoPhepMucLog = "Verbose, Debug, Information, Warning, Error, Fatal";

    private static Dictionary<string, LogEventLevel> DocMucLogRieng(IConfiguration c, BoDoc d)
    {
        var kq = new Dictionary<string, LogEventLevel>();
        foreach (var muc in c.GetSection("Serilog:MinimumLevel:Override").GetChildren())
        {
            if (LaMucLog(muc.Value ?? "", out var level)) kq[muc.Key] = level;
            else d.Loi.Add(new LoiCauHinh(muc.Path, muc.Value ?? "", ChoPhepMucLog, "(bỏ qua)"));
        }
        return kq;
    }

    // Enum.TryParse nhan ca so ("7") nen kiem them IsDefined
    private static bool LaMucLog(string s, out LogEventLevel muc) =>
        Enum.TryParse(s, ignoreCase: true, out muc) && !int.TryParse(s, out _) && Enum.IsDefined(muc);

    private sealed class BoDoc(IConfiguration c)
    {
        public List<LoiCauHinh> Loi { get; } = [];

        public double So(string khoa, double macDinh, double min, double max) =>
            Lay(khoa, macDinh, $"số từ {min.ToString(CultureInfo.InvariantCulture)} đến {max.ToString(CultureInfo.InvariantCulture)}",
                s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= min && v <= max ? v : null);

        public int SoNguyen(string khoa, int macDinh, int min, int max) =>
            Lay(khoa, macDinh, $"số nguyên từ {min} đến {max}",
                s => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) && v >= min && v <= max ? v : null);

        public bool Bool(string khoa, bool macDinh) =>
            Lay(khoa, macDinh, "true hoặc false", s => bool.TryParse(s, out bool v) ? v : null);

        public string Chuoi(string khoa, string macDinh, string choPhep, Func<string, bool> hopLe)
        {
            string? s = c[khoa];
            if (s is null) return macDinh;
            if (hopLe(s)) return s.Trim();
            Loi.Add(new LoiCauHinh(khoa, s, choPhep, macDinh));
            return macDinh;
        }

        // Khoa khong co trong file thi dung mac dinh, khong bao loi
        private T Lay<T>(string khoa, T macDinh, string choPhep, Func<string, T?> doc) where T : struct
        {
            string? s = c[khoa];
            if (s is null) return macDinh;
            if (doc(s.Trim()) is { } v) return v;
            Loi.Add(new LoiCauHinh(khoa, s, choPhep, Convert.ToString(macDinh, CultureInfo.InvariantCulture)!));
            return macDinh;
        }
    }
}
