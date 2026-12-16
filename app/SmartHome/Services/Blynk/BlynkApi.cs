using System.Globalization;
using System.Text.Json;
using SmartHome.Models;

namespace SmartHome.Services.Blynk;

// Bang pin Blynk va dinh dang yeu cau/tra loi cua HTTPS API (thuan, khong goi mang)
// V0 mo cua, V1 nhiet do, V2 do am, V3 gas, V4-V7 den PK, den HL, den PN, quat, V8 trang thai cua, V9 ESP32 online
// Event bao_dong: gas canh bao, nguoi la, dot nhap
public static class BlynkApi
{
    public const int PinMoCua = 0;
    public const int PinNhietDo = 1;
    public const int PinDoAm = 2;
    public const int PinGas = 3;
    public const int PinCua = 8;
    public const int PinEsp32 = 9;
    public const string MaBaoDong = "bao_dong";

    private static readonly ThietBi[] ThietBiTheoPinTuV4 =
        [ThietBi.DenPhongKhach, ThietBi.DenHanhLang, ThietBi.DenPhongNgu, ThietBi.Quat];

    // V0 va V4-V7: pin ma dien thoai co the bam
    public static readonly int[] PinNhanLenh = [PinMoCua, .. Enumerable.Range(4, 4)];

    public static ThietBi? ThietBiTheoPin(int pin) => pin is >= 4 and <= 7 ? ThietBiTheoPinTuV4[pin - 4] : null;

    public static int PinThietBi(ThietBi t) => 4 + Array.IndexOf(ThietBiTheoPinTuV4, t);

    public static IEnumerable<ThietBi> CacThietBi => ThietBiTheoPinTuV4;

    public static string GiaTriBatTat(bool bat) => bat ? "1" : "0";

    public static string? GiaTriCua(TrangThaiCua c) => c switch { TrangThaiCua.Mo => "1", TrangThaiCua.Dong => "0", _ => null };

    public static string So(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    public static string UrlDoc(string token, IEnumerable<int> pin) =>
        $"/external/api/get?token={Uri.EscapeDataString(token)}&{string.Join('&', pin.Select(p => $"v{p}"))}";

    public static string UrlGhi(string token, IEnumerable<KeyValuePair<int, string>> giaTri) =>
        $"/external/api/batch/update?token={Uri.EscapeDataString(token)}&"
        + string.Join('&', giaTri.Select(g => $"v{g.Key}={Uri.EscapeDataString(g.Value)}"));

    public static string UrlSuKien(string token, string moTa) =>
        $"/external/api/logEvent?token={Uri.EscapeDataString(token)}&code={MaBaoDong}&description={Uri.EscapeDataString(moTa)}";

    public static string MoTaBaoDong(LoaiCanhBao loai) => loai switch
    {
        LoaiCanhBao.Gas => "Gas vượt ngưỡng cảnh báo",
        LoaiCanhBao.NguoiLa => "Có người lạ trước cửa, đã từ chối",
        LoaiCanhBao.DotNhap => "Phát hiện đột nhập",
        _ => "Cảnh báo",
    };

    // Gas vua chuyen sang CANH_BAO (khong tinh khi da o CANH_BAO hoac dang THONG_GIO)
    public static bool GasVuaCanhBao(string? truoc, string? nay) => nay == "CANH_BAO" && truoc != "CANH_BAO";

    // {"v0":"1","v4":0}: gia tri chuoi hoac so; bo qua khoa la. Sai dinh dang -> null
    public static Dictionary<int, string>? DocTraLoi(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var kq = new Dictionary<int, string>();
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (p.Name.Length < 2 || p.Name[0] != 'v' || !int.TryParse(p.Name.AsSpan(1), out int pin)) continue;
                kq[pin] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? "" : p.Value.ToString();
            }
            return kq;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
