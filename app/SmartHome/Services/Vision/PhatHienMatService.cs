using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

// Tim mat bang det_500m.onnx (InsightFace buffalo_s). Anh thu nho giu ti le vao o 640x640,
// chuan hoa (pixel - 127.5) / 128, kenh RGB. Thieu model thi SanSang = false, khong nem loi.
public sealed class PhatHienMatService : IPhatHienMatService, IDisposable
{
    private const int KichThuoc = 640;
    private const float NguongDiem = 0.5f;
    private const float NguongIou = 0.4f;
    private const float GiaTriDem = -127.5f / 128f;

    private readonly ILogger<PhatHienMatService> _logger;
    private readonly InferenceSession? _phien;
    private readonly string _tenVao = "";
    private readonly float[] _dauVao = new float[3 * KichThuoc * KichThuoc];
    private readonly object _khoa = new();
    private bool _daDong;
    private byte[] _pixelNho = [];

    public PhatHienMatService(IOptions<CauHinhNhanDien> nhanDien, ILogger<PhatHienMatService> logger)
    {
        _logger = logger;
        string duongDan = Path.Combine(KiemTraModel.ThuMuc, "det_500m.onnx");
        if (!File.Exists(duongDan)) return;

        try
        {
            using var tuyChon = TuyChonOnnx.Tao(nhanDien.Value.SoLuong);
            _phien = new InferenceSession(duongDan, tuyChon);
            _tenVao = _phien.InputMetadata.Keys.First();
            _logger.LogInformation("Đã nạp model tìm mặt {Model}", "det_500m.onnx");
        }
        catch (OnnxRuntimeException ex)
        {
            _logger.LogError(ex, "Không nạp được model tìm mặt {Model}", duongDan);
        }
    }

    public bool SanSang => _phien != null;

    public IReadOnlyList<MatPhatHien> Tim(KhungHinh khung)
    {
        if (_phien is null) return [];

        lock (_khoa)
        {
            if (_daDong) return [];
            float tiLe = ChuanBiDauVao(khung);
            var dauVao = NamedOnnxValue.CreateFromTensor(_tenVao,
                new DenseTensor<float>(_dauVao, [1, 3, KichThuoc, KichThuoc]));
            using var dauRa = _phien.Run([dauVao]);
            var cacMat = GiaiMaScrfd.GiaiMa(TachDauRa(dauRa), KichThuoc, tiLe, NguongDiem);
            return GiaiMaScrfd.LocTrung(cacMat, NguongIou);
        }
    }

    // Thu nho anh giu ti le, dat goc tren trai, phan con lai la mau den da chuan hoa
    private float ChuanBiDauVao(KhungHinh khung)
    {
        float tiLe = Math.Min((float)KichThuoc / khung.Rong, (float)KichThuoc / khung.Cao);
        int rong = Math.Max(1, (int)(khung.Rong * tiLe));
        int cao = Math.Max(1, (int)(khung.Cao * tiLe));

        using var goc = Mat.FromPixelData(khung.Cao, khung.Rong, MatType.CV_8UC3, khung.Bgr);
        using var nho = new Mat();
        Cv2.Resize(goc, nho, new Size(rong, cao));

        int soByte = rong * cao * 3;
        if (_pixelNho.Length != soByte) _pixelNho = new byte[soByte];
        Marshal.Copy(nho.Data, _pixelNho, 0, soByte);

        Array.Fill(_dauVao, GiaTriDem);
        int mat = KichThuoc * KichThuoc;
        for (int y = 0; y < cao; y++)
        {
            for (int x = 0; x < rong; x++)
            {
                int nguon = (y * rong + x) * 3;
                int dich = y * KichThuoc + x;
                _dauVao[dich] = (_pixelNho[nguon + 2] - 127.5f) / 128f;
                _dauVao[mat + dich] = (_pixelNho[nguon + 1] - 127.5f) / 128f;
                _dauVao[2 * mat + dich] = (_pixelNho[nguon] - 127.5f) / 128f;
            }
        }
        return tiLe;
    }

    // Nhan dang dau ra theo so cot cuoi (1 diem, 4 khung, 10 diem moc) va so anchor (buoc 8/16/32),
    // khong phu thuoc thu tu dau ra trong file model.
    private static List<GiaiMaScrfd.DauRaBuoc> TachDauRa(IDisposableReadOnlyCollection<DisposableNamedOnnxValue> dauRa)
    {
        var theoBuoc = new Dictionary<int, float[]?[]>();
        foreach (var gt in dauRa)
        {
            var tensor = gt.AsTensor<float>();
            int cot = tensor.Dimensions[^1];
            int soAnchor = (int)(tensor.Length / cot);
            int buoc = (int)Math.Round(Math.Sqrt((double)KichThuoc * KichThuoc * GiaiMaScrfd.SoAnchor / soAnchor));
            int viTri = cot switch { 1 => 0, 4 => 1, 10 => 2, _ => -1 };
            if (viTri < 0) continue;
            if (!theoBuoc.TryGetValue(buoc, out var bo)) theoBuoc[buoc] = bo = new float[]?[3];
            bo[viTri] = tensor.ToArray();
        }
        return theoBuoc
            .Where(p => p.Value.All(a => a != null))
            .Select(p => new GiaiMaScrfd.DauRaBuoc(p.Key, p.Value[0]!, p.Value[1]!, p.Value[2]!))
            .ToList();
    }

    // Cho khung dang xu ly xong roi moi dong model; khung den sau bi bo qua
    public void Dispose()
    {
        lock (_khoa)
        {
            _daDong = true;
            _phien?.Dispose();
        }
    }
}
