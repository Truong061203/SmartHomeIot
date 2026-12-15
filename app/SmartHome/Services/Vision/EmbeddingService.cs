using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

// Lay embedding bang w600k_mbf.onnx. Dau vao: mat da can 112x112, RGB, (pixel - 127.5) / 127.5, NCHW.
// Thieu model thi SanSang = false, khong nem loi.
public sealed class EmbeddingService : IEmbeddingService, IDisposable
{
    private const int Co = CanMat.KichThuoc;

    private readonly ILogger<EmbeddingService> _logger;
    private readonly InferenceSession? _phien;
    private readonly string _tenVao = "";
    private readonly float[] _dauVao = new float[3 * Co * Co];
    private readonly byte[] _pixel = new byte[3 * Co * Co];
    private readonly object _khoa = new();
    private readonly string? _thuMucDebug;
    private bool _daLuuAnh;
    private bool _daDong;

    public EmbeddingService(IConfiguration cauHinh, IOptions<CauHinhNhanDien> nhanDien, ILogger<EmbeddingService> logger)
    {
        _logger = logger;
        if (nhanDien.Value.LuuAnhCanMat) _thuMucDebug = Path.Combine(ThuMucDuLieu.Lay(cauHinh), "debug");

        string duongDan = Path.Combine(KiemTraModel.ThuMuc, "w600k_mbf.onnx");
        if (!File.Exists(duongDan)) return;
        try
        {
            using var tuyChon = TuyChonOnnx.Tao(nhanDien.Value.SoLuong);
            _phien = new InferenceSession(duongDan, tuyChon);
            _tenVao = _phien.InputMetadata.Keys.First();
            _logger.LogInformation("Đã nạp model embedding {Model}", "w600k_mbf.onnx");
        }
        catch (OnnxRuntimeException ex)
        {
            _logger.LogError(ex, "Không nạp được model embedding {Model}", duongDan);
        }
    }

    public bool SanSang => _phien != null;

    public float[]? Lay(KhungHinh khung, MatPhatHien mat)
    {
        if (_phien is null) throw new InvalidOperationException("Chưa nạp model embedding");

        lock (_khoa)
        {
            if (_daDong) return null;
            using (var goc = Mat.FromPixelData(khung.Cao, khung.Rong, MatType.CV_8UC3, khung.Bgr))
            using (var daCan = CanMat.Can(goc, mat.DiemMoc))
            {
                LuuAnhNeuCan(daCan);
                ChuanBiDauVao(daCan);
            }
            var dauVao = NamedOnnxValue.CreateFromTensor(_tenVao, new DenseTensor<float>(_dauVao, [1, 3, Co, Co]));
            using var dauRa = _phien.Run([dauVao]);
            float[] embedding = dauRa[0].AsTensor<float>().ToArray();
            SoKhop.ChuanHoaL2(embedding);
            return embedding;
        }
    }

    // BGR xen ke -> 3 mat phang R, G, B
    private void ChuanBiDauVao(Mat daCan)
    {
        Marshal.Copy(daCan.Data, _pixel, 0, _pixel.Length);
        const int MatPhang = Co * Co;
        for (int i = 0; i < MatPhang; i++)
        {
            _dauVao[i] = (_pixel[3 * i + 2] - 127.5f) / 127.5f;
            _dauVao[MatPhang + i] = (_pixel[3 * i + 1] - 127.5f) / 127.5f;
            _dauVao[2 * MatPhang + i] = (_pixel[3 * i] - 127.5f) / 127.5f;
        }
    }

    // Chi luu anh dau tien moi lan chay, de nhin xem can mat dung chua (bat bang NhanDien:LuuAnhCanMat)
    private void LuuAnhNeuCan(Mat daCan)
    {
        if (_thuMucDebug is null || _daLuuAnh) return;
        _daLuuAnh = true;
        Directory.CreateDirectory(_thuMucDebug);
        string duongDan = Path.Combine(_thuMucDebug, $"can_mat_{DateTime.Now:yyyyMMdd_HHmmss}.jpg");
        Cv2.ImWrite(duongDan, daCan);
        _logger.LogInformation("Đã lưu ảnh mặt đã căn 112x112 vào {DuongDan}, xem xong thì xóa", duongDan);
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
