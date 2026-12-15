using System.IO;
using System.Windows.Media.Imaging;

namespace SmartHome.Helpers;

// Doc anh tu file thanh BitmapImage (OnLoad de khong khoa file, Freeze de dung o moi luong)
public static class DocAnhFile
{
    public static BitmapImage? Doc(string? file)
    {
        if (file is null) return null;
        try
        {
            var anh = new BitmapImage();
            anh.BeginInit();
            anh.CacheOption = BitmapCacheOption.OnLoad;
            anh.UriSource = new Uri(file);
            anh.EndInit();
            anh.Freeze();
            return anh;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException)
        {
            return null;
        }
    }
}
