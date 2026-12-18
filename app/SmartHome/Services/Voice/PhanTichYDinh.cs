using System.Text.RegularExpressions;

namespace SmartHome.Services.Voice;

internal static partial class PhanTichYDinh
{
    // Chỉ tách lời gọi và lời nhờ ở rìa câu. Từ chưa biết giữa các đích không được bỏ qua.
    [GeneratedRegex(@"^(?:xin chào |chào |ê |này |alo |a lô )?(?:nhà ơi |(?:bạn|mày|em|anh|chị|cô|chú|trợ lý) (?:ơi )?)?")]
    private static partial Regex LoiGoi();

    [GeneratedRegex(@"^(?:(?:vui lòng|làm ơn|hãy|tôi muốn|mình muốn|tao muốn|tớ muốn|giúp tôi|giúp mình|cho tôi|cho mình|bạn) )*$")]
    private static partial Regex LoiNho();

    internal static string BoLoiGoi(string cau) => LoiGoi().Replace(cau, "", 1);

    internal static bool LaLoiNho(string[] tu, int soTu) =>
        soTu == 0 || LoiNho().IsMatch(string.Join(" ", tu, 0, soTu) + " ");

    internal static bool CamDieuKhien(string[] tu) =>
        tu.Any(t => t is "đừng" or "chớ" or "không" or "chưa" or "khỏi" or "hoặc" or "hay"
            or "nếu" or "thì" or "khi" or "hủy" or "huỷ" or "thôi" or "ai" or "đã" or "đang"
            or "sao" or "liệu" or "chẳng" or "cấm" or "khoan" or "đợi" or "lát" or "sẽ" or "bỏ");

    internal static bool CoYHuy(string cau) =>
        cau.Split(' ').Any(t => t is "hủy" or "huỷ" or "thôi" or "không" or "đừng" or "khỏi" or "chớ") ||
        cau.Contains("bỏ qua", StringComparison.Ordinal);

    // Chỉ chấp nhận dạng hỏi rõ ràng, không dùng riêng chữ "bật" để suy ra ý định.
    [GeneratedRegex(@"^(?:cho (?:tôi|mình|tao|tớ|em) hỏi |kiểm tra (?:giúp tôi )?)?(?<ten>.+?) (?:có )?(?:đang |đã )?(?:bật|tắt) (?:hay (?:bật|tắt)|không|chưa|rồi chưa|phải không)(?: vậy| ạ| nhỉ| cô| bạn| em| anh| chị| thế)?$")]
    private static partial Regex MauTrangThai();

    // "quạt tắt đi nhé": phải có lời ra lệnh ở cuối, vì "quạt tắt", "quạt bật rồi" chỉ là câu kể.
    [GeneratedRegex(@"^(?<ten>.+?) (?<hd>bật|tắt|mở)(?: luôn)?(?: (?:(?<!tắt )lên|đi|nhé|nha|(?:giúp|giùm|hộ|cho) (?:tôi|mình|tao|tớ|em|anh|chị)|giúp|giùm|hộ))+(?: (?:luôn|với|nhé|nha|ạ))*$")]
    private static partial Regex MauCauDao();

    internal static (string Ten, string DongTu)? CauDao(string cau)
    {
        var khop = MauCauDao().Match(cau);
        return khop.Success ? (khop.Groups["ten"].Value, khop.Groups["hd"].Value) : null;
    }

    internal static string? DichTrangThai(string cau)
    {
        var khop = MauTrangThai().Match(cau);
        return khop.Success ? khop.Groups["ten"].Value : null;
    }
}
