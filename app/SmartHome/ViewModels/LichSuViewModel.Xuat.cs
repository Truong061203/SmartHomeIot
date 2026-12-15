using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace SmartHome.ViewModels;

public sealed partial class LichSuViewModel
{
    // Xuat bang Nhat ky lenh dang hien ra CSV (Admin)
    [RelayCommand]
    private void Xuat()
    {
        var hop = new SaveFileDialog { Filter = "CSV|*.csv", FileName = $"nhat-ky-lenh-{DateTime.Now:yyyyMMdd}.csv" };
        if (hop.ShowDialog() != true) return;
        var sb = new StringBuilder("Mã,Thời gian,Nguồn,Người,Thiết bị,Lệnh,Kết quả,Đáp ứng (ms),Lý do\n");
        foreach (var d in DongNhatKy)
            sb.AppendLine(string.Join(",", new[] { d.Ma, d.Gio, d.Nguon, d.Nguoi, d.ThietBi, d.Lenh, d.KetQua, d.Ms, d.LyDo }
                .Select(x => $"\"{x.Replace("\"", "\"\"")}\"")));
        File.WriteAllText(hop.FileName, sb.ToString(), new UTF8Encoding(true));
    }
}
