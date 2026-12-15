using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using SmartHome.Models;

namespace SmartHome.Services.Vision;

// Liet ke webcam qua DirectShow, cung thu tu ma OpenCV (DSHOW) dung de mo theo so.
internal static class DirectShowWebcam
{
    // Liet ke thiet bi va mo VideoCapture (cung dung DirectShow) khong duoc chay chong nhau tren nhieu thread
    internal static readonly object Khoa = new();

    public static List<WebcamTimThay> LietKe()
    {
        var ketQua = new List<WebcamTimThay>();
        DuyetMoniker((moniker, chiSo) =>
        {
            var (ten, duongDan) = DocTen(moniker);
            string tenHien = ten ?? $"Camera {chiSo}";
            ketQua.Add(new WebcamTimThay(chiSo, tenHien, duongDan ?? tenHien));
            return false;
        });
        return ketQua;
    }

    public static List<DoPhanGiai> LayDoPhanGiai(string duongDan)
    {
        var ketQua = new List<DoPhanGiai>();
        DuyetMoniker((moniker, chiSo) =>
        {
            var (ten, path) = DocTen(moniker);
            if ((path ?? ten ?? $"Camera {chiSo}") != duongDan) return false;
            DocDoPhanGiai(moniker, ketQua);
            return true;
        });
        ketQua.Sort((a, b) => a.SoDiem.CompareTo(b.SoDiem));
        return ketQua;
    }

    // xuLy tra true de dung duyet
    private static void DuyetMoniker(Func<IMoniker, int, bool> xuLy)
    {
        lock (Khoa) DuyetMonikerTrongKhoa(xuLy);
    }

    private static void DuyetMonikerTrongKhoa(Func<IMoniker, int, bool> xuLy)
    {
        var kieu = Type.GetTypeFromCLSID(DirectShowGuid.SystemDeviceEnum, throwOnError: true)!;
        var lietKe = (ICreateDevEnum)Activator.CreateInstance(kieu)!;
        IEnumMoniker? danhSach = null;
        try
        {
            var nhom = DirectShowGuid.VideoInputCategory;
            // S_FALSE (1): may khong co webcam nao
            if (lietKe.CreateClassEnumerator(ref nhom, out danhSach, 0) != 0 || danhSach is null) return;

            var mot = new IMoniker[1];
            for (int chiSo = 0; danhSach.Next(1, mot, IntPtr.Zero) == 0; chiSo++)
            {
                bool dung = xuLy(mot[0], chiSo);
                Marshal.ReleaseComObject(mot[0]);
                if (dung) return;
            }
        }
        finally
        {
            if (danhSach != null) Marshal.ReleaseComObject(danhSach);
            Marshal.ReleaseComObject(lietKe);
        }
    }

    private static (string? Ten, string? DuongDan) DocTen(IMoniker moniker)
    {
        var giaoDien = typeof(IPropertyBag).GUID;
        moniker.BindToStorage(null!, null!, ref giaoDien, out object tui);
        try
        {
            var bag = (IPropertyBag)tui;
            string? ten = bag.Read("FriendlyName", out object? giaTriTen, IntPtr.Zero) == 0 ? giaTriTen as string : null;
            string? duongDan = bag.Read("DevicePath", out object? giaTriPath, IntPtr.Zero) == 0 ? giaTriPath as string : null;
            return (ten, duongDan);
        }
        finally
        {
            Marshal.ReleaseComObject(tui);
        }
    }

    private static void DocDoPhanGiai(IMoniker moniker, List<DoPhanGiai> ketQua)
    {
        var giaoDienBoLoc = typeof(IBaseFilter).GUID;
        moniker.BindToObject(null!, null!, ref giaoDienBoLoc, out object nguon);
        object? builder = null;
        object? doThi = null;
        object? cauHinh = null;
        try
        {
            builder = Activator.CreateInstance(Type.GetTypeFromCLSID(DirectShowGuid.CaptureGraphBuilder2, true)!)!;
            doThi = Activator.CreateInstance(Type.GetTypeFromCLSID(DirectShowGuid.FilterGraph, true)!)!;
            var boXay = (ICaptureGraphBuilder2)builder;
            boXay.SetFiltergraph((IFilterGraph)doThi);
            ((IFilterGraph)doThi).AddFilter((IBaseFilter)nguon, "Webcam");

            var nhom = DirectShowGuid.PinCategoryCapture;
            var loai = DirectShowGuid.MediaTypeVideo;
            var giaoDien = typeof(IAMStreamConfig).GUID;
            if (boXay.FindInterface(ref nhom, ref loai, (IBaseFilter)nguon, ref giaoDien, out cauHinh) != 0 || cauHinh is null) return;
            DocCacMuc((IAMStreamConfig)cauHinh, ketQua);
        }
        finally
        {
            foreach (var doiTuong in new[] { cauHinh, builder, doThi, nguon })
            {
                if (doiTuong != null) Marshal.ReleaseComObject(doiTuong);
            }
        }
    }

    private static void DocCacMuc(IAMStreamConfig cauHinh, List<DoPhanGiai> ketQua)
    {
        if (cauHinh.GetNumberOfCapabilities(out int soLuong, out int coBoNho) != 0) return;
        IntPtr khaNang = Marshal.AllocCoTaskMem(Math.Max(coBoNho, 128));
        try
        {
            for (int i = 0; i < soLuong; i++)
            {
                if (cauHinh.GetStreamCaps(i, out IntPtr kieu, khaNang) != 0 || kieu == IntPtr.Zero) continue;
                var muc = DocKichThuoc(kieu);
                if (muc != null && !ketQua.Contains(muc)) ketQua.Add(muc);
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(khaNang);
        }
    }

    // Doc rong/cao trong BITMAPINFOHEADER roi giai phong AM_MEDIA_TYPE
    private static DoPhanGiai? DocKichThuoc(IntPtr con)
    {
        var kieu = Marshal.PtrToStructure<KieuMedia>(con);
        try
        {
            // BITMAPINFOHEADER bat dau o byte 48 (VIDEOINFOHEADER) hoac 72 (VIDEOINFOHEADER2)
            bool laV1 = kieu.KieuDinhDang == DirectShowGuid.FormatVideoInfo;
            bool laV2 = kieu.KieuDinhDang == DirectShowGuid.FormatVideoInfo2;
            int viTri = laV1 ? 48 : 72;
            if ((!laV1 && !laV2) || kieu.DinhDang == IntPtr.Zero || kieu.SoByteDinhDang < viTri + 12) return null;

            int rong = Marshal.ReadInt32(kieu.DinhDang, viTri + 4);
            int cao = Math.Abs(Marshal.ReadInt32(kieu.DinhDang, viTri + 8));
            return rong > 0 && cao > 0 ? new DoPhanGiai(rong, cao) : null;
        }
        finally
        {
            if (kieu.Unknown != IntPtr.Zero) Marshal.Release(kieu.Unknown);
            Marshal.FreeCoTaskMem(kieu.DinhDang);
            Marshal.FreeCoTaskMem(con);
        }
    }
}
