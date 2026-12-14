using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SmartHome.Models;

namespace SmartHome.Helpers;

// Ve khung camera vao mot WriteableBitmap dung lai. Khung truoc chua ve xong thi bo khung moi,
// de hang doi giao dien khong bi don (cho de gay giat hinh nhat). Dung cho khung xem truoc.
public sealed class VeKhungHinh
{
    private readonly Dispatcher _dispatcher;
    private readonly Action<WriteableBitmap> _coAnhMoi;
    private byte[] _buffer = [];
    private int _dangChoVe;
    private WriteableBitmap? _anh;

    // coAnhMoi: goi tren thread giao dien khi tao bitmap moi (lan dau hoac doi kich thuoc)
    public VeKhungHinh(Dispatcher dispatcher, Action<WriteableBitmap> coAnhMoi)
    {
        _dispatcher = dispatcher;
        _coAnhMoi = coAnhMoi;
    }

    // Goi tu thread doc camera: chi chep nhanh roi tra ve
    public void NhanKhung(KhungHinh khung)
    {
        if (Interlocked.CompareExchange(ref _dangChoVe, 1, 0) == 1) return;

        if (_buffer.Length != khung.Bgr.Length) _buffer = new byte[khung.Bgr.Length];
        Buffer.BlockCopy(khung.Bgr, 0, _buffer, 0, khung.Bgr.Length);
        int rong = khung.Rong;
        int cao = khung.Cao;
        _dispatcher.InvokeAsync(() => Ve(rong, cao), DispatcherPriority.Render);
    }

    private void Ve(int rong, int cao)
    {
        try
        {
            if (_anh is null || _anh.PixelWidth != rong || _anh.PixelHeight != cao)
            {
                _anh = new WriteableBitmap(rong, cao, 96, 96, PixelFormats.Bgr24, null);
                _coAnhMoi(_anh);
            }
            _anh.WritePixels(new Int32Rect(0, 0, rong, cao), _buffer, rong * 3, 0);
        }
        finally
        {
            Volatile.Write(ref _dangChoVe, 0);
        }
    }
}
