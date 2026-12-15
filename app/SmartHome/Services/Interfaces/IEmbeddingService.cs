using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Lay embedding khuon mat bang w600k_mbf.onnx (InsightFace buffalo_s).
public interface IEmbeddingService
{
    // false khi thieu file model hoac nap model loi
    bool SanSang { get; }

    // 512 so da chuan hoa L2; mat duoc can theo 5 diem moc truoc khi dua vao model.
    // null khi app dang tat (model da dong).
    float[]? Lay(KhungHinh khung, MatPhatHien mat);
}
