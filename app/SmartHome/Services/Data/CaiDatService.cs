using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Data;

// Doc/ghi data/settings.json. Ghi ra file tam roi thay file cu, tat ngang luc ghi cung khong hong file.
public sealed class CaiDatService : ICaiDatService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _duongDan;
    private readonly ILogger<CaiDatService> _logger;
    private readonly object _khoa = new();

    public CaiDatService(IConfiguration cauHinh, ILogger<CaiDatService> logger)
    {
        _duongDan = Path.Combine(ThuMucDuLieu.Lay(cauHinh), "settings.json");
        _logger = logger;
    }

    public CaiDatNguoiDung Doc()
    {
        lock (_khoa)
        {
            if (!File.Exists(_duongDan)) return new CaiDatNguoiDung();
            try
            {
                return JsonSerializer.Deserialize<CaiDatNguoiDung>(File.ReadAllText(_duongDan), Json) ?? new CaiDatNguoiDung();
            }
            catch (JsonException ex)
            {
                string saoLuu = $"{_duongDan}.loi-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Copy(_duongDan, saoLuu, overwrite: true);
                _logger.LogError(ex, "Đọc settings.json thất bại vì sai định dạng, đã chép sang {SaoLuu} và dùng cài đặt trống", saoLuu);
                return new CaiDatNguoiDung();
            }
        }
    }

    public void Luu(CaiDatNguoiDung caiDat)
    {
        lock (_khoa)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_duongDan)!);
            string tam = _duongDan + ".tmp";
            File.WriteAllText(tam, JsonSerializer.Serialize(caiDat, Json));
            File.Move(tam, _duongDan, overwrite: true);
        }
    }
}
