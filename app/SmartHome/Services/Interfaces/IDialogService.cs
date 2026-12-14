namespace SmartHome.Services.Interfaces;

public interface IDialogService
{
    // boLoc theo cu phap OpenFileDialog ("Video|*.mp4;*.avi"); null khi nguoi dung huy
    string? ChonFile(string tieuDe, string boLoc);

    // Mo man Kiosk toan man hinh; dong thi tu Dispose ViewModel
    void MoKiosk();
}
