namespace SmartHome.Services.Voice;

// Lọc theo năng lượng từng khung PCM16 mono 50 ms. Giữ 200 ms hai bên để không cắt phụ âm.
public sealed class BoLocGiongNoi
{
    private const int Khung = 800;
    private const int ToiDa = 16000 * 8;
    private readonly float[] _mau = new float[ToiDa];
    private int _soMau;
    private int _dau = -1;
    private int _cuoi;
    private int _lienTiep;
    private double _tong;
    private double _nen = 0.015;
    public float Muc { get; private set; }
    public bool NenDung => _soMau >= ToiDa || (_dau >= 0 && _soMau - _cuoi >= 16 * Khung);

    public void Them(ReadOnlySpan<byte> pcm)
    {
        for (int i = 0; i + 1 < pcm.Length && !NenDung; i += 2)
        {
            float x = BitConverter.ToInt16(pcm[i..]) / 32768f;
            _mau[_soMau++] = x;
            _tong += x * x;
            if (_soMau % Khung != 0) continue;
            double rms = Math.Sqrt(_tong / Khung);
            _tong = 0;
            Muc = (float)Math.Min(1, rms * 4);
            // Bám mức nền trước khi có lời. Giới hạn ước lượng để vẫn bắt được người nói ngay.
            if (_dau < 0 && _lienTiep == 0)
                _nen = Math.Min(_nen, rms);
            double nguong = _dau < 0 ? Math.Max(0.005, 1.8 * _nen) : Math.Max(0.005, 1.35 * _nen);
            if (rms >= nguong)
            {
                _lienTiep++;
                if (_dau < 0 && _lienTiep >= 2) _dau = Math.Max(0, _soMau - 6 * Khung);
                if (_dau >= 0) _cuoi = _soMau;
            }
            else
            {
                _lienTiep = 0;
                if (_dau < 0) _nen = Math.Min(0.015, _nen * 0.9 + rms * 0.1);
            }
        }
    }

    // Mic laptop thu giọng rất nhỏ (đỉnh 0,03–0,10), bộ nhận dạng nghe sai chữ "tắt". Nâng đỉnh lên 0,3; không hạ giọng to.
    private static void NangGiongNho(Span<float> mau)
    {
        float dinh = 0;
        foreach (float x in mau) dinh = Math.Max(dinh, Math.Abs(x));
        if (dinh <= 0.002f || dinh >= 0.3f) return;
        float heSo = Math.Min(30f, 0.3f / dinh);
        for (int i = 0; i < mau.Length; i++) mau[i] *= heSo;
    }

    public float[] LayMau()
    {
        if (_dau < 0) return [];
        int n = Math.Min(_soMau, _cuoi + 4 * Khung) - _dau;
        // Đệm câu ngắn lên tối thiểu 1,2 s cho bộ nhận dạng. Chỉ đệm câu đã có tiếng, không kéo dài thời gian thu.
        var ketQua = new float[Math.Max(n, 19200)];
        Array.Copy(_mau, _dau, ketQua, 0, n);
        NangGiongNho(ketQua.AsSpan(0, n));
        return ketQua;
    }
}
