using Microsoft.ML.OnnxRuntime;

namespace SmartHome.Services.Vision;

// Tuy chon phien ONNX dung chung: soLuong <= 0 la de ONNX Runtime tu chon
public static class TuyChonOnnx
{
    public static SessionOptions Tao(int soLuong)
    {
        var tuyChon = new SessionOptions();
        if (soLuong > 0) tuyChon.IntraOpNumThreads = soLuong;
        return tuyChon;
    }
}
