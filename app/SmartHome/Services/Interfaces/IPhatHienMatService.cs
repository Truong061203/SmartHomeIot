using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Tim cac khuon mat tren mot khung hinh (model det_500m).
public interface IPhatHienMatService
{
    // false khi thieu file model hoac nap model loi
    bool SanSang { get; }

    IReadOnlyList<MatPhatHien> Tim(KhungHinh khung);
}
