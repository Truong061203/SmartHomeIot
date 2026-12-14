using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace SmartHome.Services.Vision;

// Khai bao COM cua DirectShow, chi phan can de liet ke webcam va doc cac muc do phan giai.
// Interface chi khai bao cac ham dau cua vtable, dung thu tu, ham sau khong dung thi bo.
internal static class DirectShowGuid
{
    public static readonly Guid SystemDeviceEnum = new("62BE5D10-60EB-11D0-BD3B-00A0C911CE86");
    public static readonly Guid VideoInputCategory = new("860BB310-5D01-11D0-BD3B-00A0C911CE86");
    public static readonly Guid CaptureGraphBuilder2 = new("BF87B6E1-8C27-11D0-B3F0-00AA003761C5");
    public static readonly Guid FilterGraph = new("E436EBB3-524F-11CE-9F53-0020AF0BA770");
    public static readonly Guid PinCategoryCapture = new("FB6C4281-0353-11D1-905F-0000C0CC16BA");
    public static readonly Guid MediaTypeVideo = new("73646976-0000-0010-8000-00AA00389B71");
    public static readonly Guid FormatVideoInfo = new("05589F80-C356-11CE-BF01-00AA0055595A");
    public static readonly Guid FormatVideoInfo2 = new("F72A76A0-EB0A-11D0-ACE4-0000C0CC16BA");
}

[ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICreateDevEnum
{
    [PreserveSig]
    int CreateClassEnumerator(ref Guid loaiThietBi, out IEnumMoniker? danhSach, int co);
}

[ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyBag
{
    [PreserveSig]
    int Read([MarshalAs(UnmanagedType.LPWStr)] string ten, [MarshalAs(UnmanagedType.Struct)] out object? giaTri, IntPtr ghiLoi);
}

[ComImport, Guid("56A86895-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IBaseFilter
{
}

[ComImport, Guid("56A8689F-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFilterGraph
{
    [PreserveSig]
    int AddFilter(IBaseFilter boLoc, [MarshalAs(UnmanagedType.LPWStr)] string ten);
}

[ComImport, Guid("93E5A4E0-2D50-11D2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICaptureGraphBuilder2
{
    [PreserveSig]
    int SetFiltergraph(IFilterGraph doThi);

    [PreserveSig]
    int GetFiltergraph(out IntPtr doThi);

    [PreserveSig]
    int SetOutputFileName(IntPtr loai, IntPtr tenFile, IntPtr boLoc, IntPtr ghi);

    [PreserveSig]
    int FindInterface(ref Guid nhom, ref Guid loai, IBaseFilter boLoc, ref Guid giaoDien,
        [MarshalAs(UnmanagedType.IUnknown)] out object? ketQua);
}

[ComImport, Guid("C6E13340-30AC-11D0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAMStreamConfig
{
    [PreserveSig]
    int SetFormat(IntPtr dinhDang);

    [PreserveSig]
    int GetFormat(out IntPtr dinhDang);

    [PreserveSig]
    int GetNumberOfCapabilities(out int soLuong, out int coBoNho);

    [PreserveSig]
    int GetStreamCaps(int thuTu, out IntPtr dinhDang, IntPtr khaNang);
}

// AM_MEDIA_TYPE
[StructLayout(LayoutKind.Sequential)]
internal struct KieuMedia
{
    public Guid Loai;
    public Guid LoaiCon;
    public int CoDinhCo;
    public int NenTheoThoiGian;
    public int CoMau;
    public Guid KieuDinhDang;
    public IntPtr Unknown;
    public int SoByteDinhDang;
    public IntPtr DinhDang;
}
