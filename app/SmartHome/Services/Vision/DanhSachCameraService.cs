using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

// Giu danh sach camera, luu vao settings.json moi lan doi, dieu khien CameraService.
// Chay nhu hosted service de mo app thi camera dang bat lan truoc tu chay lai.
public sealed class DanhSachCameraService : IDanhSachCameraService, IHostedService
{
    private readonly ICaiDatService _caiDat;
    private readonly ICameraService _camera;
    private readonly ILogger<DanhSachCameraService> _logger;
    private readonly CaiDatNguoiDung _duLieu;

    public DanhSachCameraService(ICaiDatService caiDat, ICameraService camera, ILogger<DanhSachCameraService> logger)
    {
        _caiDat = caiDat;
        _camera = camera;
        _logger = logger;
        _duLieu = caiDat.Doc();
        _camera.TrangThaiThayDoi += (_, _) => ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<CameraNguon> DanhSach => _duLieu.Camera;

    public event EventHandler? ThayDoi;

    public TrangThaiCamera TrangThaiCua(CameraNguon camera)
    {
        if (!camera.DangBat) return TrangThaiCamera.DaTat;
        return _camera.TrangThai == TrangThaiCamera.DaTat ? TrangThaiCamera.DangMo : _camera.TrangThai;
    }

    public double FpsCua(CameraNguon camera) =>
        camera.DangBat && _camera.TrangThai == TrangThaiCamera.CoHinh ? _camera.FpsThucTe : 0;

    public async Task BatAsync(CameraNguon camera)
    {
        foreach (var khac in _duLieu.Camera)
        {
            khac.DangBat = false;
        }
        await _camera.TatAsync();

        camera.DangBat = true;
        _caiDat.Luu(_duLieu);
        _camera.Bat(camera);
        _logger.LogInformation("Bật camera {Ten}, các nguồn khác đã tắt", camera.Ten);
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public async Task TatAsync(CameraNguon camera)
    {
        camera.DangBat = false;
        _caiDat.Luu(_duLieu);
        await _camera.TatAsync();
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public void Them(CameraNguon camera)
    {
        camera.DangBat = false;
        _duLieu.Camera.Add(camera);
        _caiDat.Luu(_duLieu);
        _logger.LogInformation("Thêm camera {Ten} ({Loai} {Nguon})", camera.Ten, camera.Loai, camera.Nguon);
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public async Task SuaAsync(CameraNguon camera, CameraNguon moi)
    {
        camera.Ten = moi.Ten;
        camera.Loai = moi.Loai;
        camera.Nguon = moi.Nguon;
        camera.DuongDanThietBi = moi.DuongDanThietBi;
        camera.Rong = moi.Rong;
        camera.Cao = moi.Cao;
        camera.LapLai = moi.LapLai;
        _caiDat.Luu(_duLieu);
        _logger.LogInformation("Sửa camera {Ten}", camera.Ten);
        if (camera.DangBat)
        {
            await _camera.TatAsync();
            _camera.Bat(camera);
        }
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public bool Xoa(CameraNguon camera, out int viTri)
    {
        viTri = _duLieu.Camera.IndexOf(camera);
        if (camera.DangBat || viTri < 0) return false;

        _duLieu.Camera.RemoveAt(viTri);
        _caiDat.Luu(_duLieu);
        _logger.LogInformation("Xoá camera {Ten}", camera.Ten);
        ThayDoi?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void HoanTacXoa(CameraNguon camera, int viTri)
    {
        _duLieu.Camera.Insert(Math.Clamp(viTri, 0, _duLieu.Camera.Count), camera);
        _caiDat.Luu(_duLieu);
        _logger.LogInformation("Hoàn tác xoá camera {Ten}", camera.Ten);
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var dangBat = _duLieu.Camera.FirstOrDefault(c => c.DangBat);
        if (dangBat != null) _camera.Bat(dangBat);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
