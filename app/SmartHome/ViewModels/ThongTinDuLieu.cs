using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;

namespace SmartHome.ViewModels;

// Tab Du lieu (ST31): duong dan goc, so anh + dung luong thu muc faces, dung luong CSDL. Chi doc.
public sealed partial class ThongTinDuLieu : ObservableObject
{
    private static readonly CultureInfo Vi = new("vi-VN");
    private readonly string _goc;
    private readonly ILogger<ThongTinDuLieu> _logger;

    public ThongTinDuLieu(IConfiguration cauHinh, ILogger<ThongTinDuLieu> logger)
    {
        _goc = ThuMucDuLieu.Lay(cauHinh);
        _logger = logger;
        DuongDan = Path.GetFullPath(_goc);
    }

    public string DuongDan { get; }

    [ObservableProperty] private string _moTaAnh = "";
    [ObservableProperty] private string _dungLuongAnh = "";
    [ObservableProperty] private string _dungLuongCsdl = "";

    public void Lam()
    {
        try
        {
            string faces = Path.Combine(_goc, "faces");
            var thuMuc = Directory.Exists(faces) ? Directory.GetDirectories(faces) : [];
            var anh = thuMuc.SelectMany(Directory.GetFiles).ToList();
            MoTaAnh = $"data/faces/<tên đăng nhập>/01.jpg … 03.jpg · {thuMuc.Length} thành viên · {anh.Count} ảnh";
            DungLuongAnh = Dinh(anh.Sum(f => new FileInfo(f).Length));
            string db = Path.Combine(_goc, "smarthome.db");
            DungLuongCsdl = Dinh(File.Exists(db) ? new FileInfo(db).Length : 0);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Đọc dung lượng thư mục dữ liệu thất bại");
        }
    }

    public static string Dinh(long byteSo) => byteSo < 1024 * 1024
        ? $"{(byteSo / 1024.0).ToString("0.#", Vi)} KB"
        : $"{(byteSo / 1048576.0).ToString("0.0", Vi)} MB";
}
