using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Mqtt;

namespace SmartHome.Tests.DieuPhoi;

// Bật/tắt đèn, quạt: chỉ coi là xong khi ESP32 báo đúng trạng thái trên topic state
public class XacNhanEsp32Tests
{
    private static readonly TimeSpan Ngan = TimeSpan.FromMilliseconds(80);
    private static readonly TimeSpan Dai = TimeSpan.FromSeconds(20);

    private static async Task<(KetQuaDieuKhien, NhatKyLenh)> GuiAsync(MachGia mach, TimeSpan cho,
        ThietBi tb = ThietBi.DenPhongKhach, bool bat = true, bool mock = false, CancellationToken ct = default)
    {
        using var dp = new DieuPhoiService(mach, mach, mach, new DieuPhoiCauHinh(() => cho, () => TimeSpan.Zero, () => mock),
            NullLogger<DieuPhoiService>.Instance);
        var kq = await dp.DieuKhienAsync(new(1, "lan", VaiTro.Admin, tb, bat, NguonLenh.Voice), ct);
        Assert.Equal(0, mach.SoNguoiNghe); // đã hủy đăng ký sự kiện
        return (kq, Assert.Single(mach.NhatKy));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StateKhop_DaXacNhanVaGhiThoiGian(bool bat)
    {
        var mach = new MachGia { TrangThai = !bat };
        mach.KhiGui = () => mach.Bao(ThietBi.DenPhongKhach, bat);
        var (kq, dong) = await GuiAsync(mach, Dai, bat: bat);
        Assert.Equal(KetQuaDieuKhien.DaXacNhan, kq);
        Assert.Equal((KetQuaLenh.Ok, null), (dong.KetQua, dong.LyDo));
        Assert.NotNull(dong.ThoiGianMs);
        Assert.NotNull(dong.ThoiGianPhanHoi);
    }

    [Fact]
    public async Task ChuaBietTrangThai_VanChoXacNhan()
    {
        var mach = new MachGia();
        mach.KhiGui = () => mach.Bao(ThietBi.DenPhongKhach, true);
        Assert.Equal(KetQuaDieuKhien.DaXacNhan, (await GuiAsync(mach, Dai)).Item1);
    }

    [Fact]
    public async Task DaOTrangThaiDo_KhongChoVaKhongGhiThoiGian()
    {
        var mach = new MachGia { TrangThai = true };
        var (kq, dong) = await GuiAsync(mach, Timeout.InfiniteTimeSpan).WaitAsync(Dai);
        Assert.Equal(KetQuaDieuKhien.DaSan, kq);
        Assert.Equal(KetQuaLenh.Ok, dong.KetQua);
        Assert.Null(dong.ThoiGianMs);
        Assert.Equal(1, mach.SoLanGui);
    }

    [Fact]
    public async Task KhongCoState_HetGioVaKhongGuiLai()
    {
        var mach = new MachGia { TrangThai = false };
        var (kq, dong) = await GuiAsync(mach, Ngan);
        Assert.Equal(KetQuaDieuKhien.KhongPhanHoi, kq);
        Assert.Equal(KetQuaLenh.KhongPhanHoi, dong.KetQua);
        Assert.Null(dong.ThoiGianMs);
        Assert.Equal(1, mach.SoLanGui);
    }

    [Theory]
    [InlineData(ThietBi.DenPhongNgu, true)]
    [InlineData(ThietBi.DenPhongKhach, false)]
    public async Task StateKhongKhop_KhongTinhLaXacNhan(ThietBi tb, bool bat)
    {
        var mach = new MachGia { TrangThai = false };
        mach.KhiGui = () => mach.Bao(tb, bat);
        Assert.Equal(KetQuaDieuKhien.KhongPhanHoi, (await GuiAsync(mach, Ngan)).Item1);
    }

    [Fact]
    public async Task GuiLoi_MatKetNoi()
    {
        var mach = new MachGia { TrangThai = false, GuiDuoc = false };
        var (kq, dong) = await GuiAsync(mach, Timeout.InfiniteTimeSpan).WaitAsync(Dai);
        Assert.Equal(KetQuaDieuKhien.MatKetNoi, kq);
        Assert.Equal(KetQuaLenh.Loi, dong.KetQua);
    }

    [Fact]
    public async Task GasLenTrongLucTatQuat_BaoQuatBiKhoa()
    {
        var mach = new MachGia { TrangThai = true };
        mach.KhiGui = () => { mach.QuatBiKhoaGas = true; mach.Bao(ThietBi.Quat, true); };
        var (kq, dong) = await GuiAsync(mach, Ngan, ThietBi.Quat, false);
        Assert.Equal(KetQuaDieuKhien.QuatBiKhoa, kq);
        Assert.Equal(KetQuaLenh.Chan, dong.KetQua);
    }

    [Fact]
    public async Task DongManGiuaChung_VanGhiLichSu()
    {
        using var huy = new CancellationTokenSource();
        var mach = new MachGia { TrangThai = false };
        mach.KhiGui = () => { huy.Cancel(); mach.Bao(ThietBi.DenPhongKhach, true); };
        Assert.Equal(KetQuaDieuKhien.DaXacNhan, (await GuiAsync(mach, Dai, ct: huy.Token)).Item1);
    }

    [Fact]
    public async Task MockKhiEsp32Offline_ChiDaGui()
    {
        var mach = new MachGia { Esp32Online = false };
        var (kq, dong) = await GuiAsync(mach, Timeout.InfiniteTimeSpan, mock: true).WaitAsync(Dai);
        Assert.Equal(KetQuaDieuKhien.DaGui, kq);
        Assert.Null(dong.ThoiGianMs);
        Assert.Equal(1, mach.SoLanGiaLap);
    }

    [Fact]
    public async Task MockKhiEsp32Online_VanChoXacNhan()
    {
        var mach = new MachGia { TrangThai = false };
        Assert.Equal(KetQuaDieuKhien.KhongPhanHoi, (await GuiAsync(mach, Ngan, mock: true)).Item1);
        Assert.Equal(0, mach.SoLanGiaLap);
    }

    [Fact]
    public async Task TinRetainedVaGiaLap_KhongPhaiXacNhan()
    {
        await using var mqtt = new MqttService(Options.Create(new CauHinhMqtt()), NullLogger<MqttService>.Instance);
        var nhan = new List<TrangThaiMoi>();
        mqtt.CoTrangThaiMoi += (_, tin) => nhan.Add(tin);
        mqtt.DocStateThietBi("home/quat/state", "ON", true);
        mqtt.GhiTrangThaiGiaLap(ThietBi.Quat, false);
        mqtt.DocStateThietBi("home/quat/state", "xyz", false);
        Assert.Empty(nhan);
        mqtt.DocStateThietBi("home/quat/state", "OFF", false);
        Assert.Equal(new TrangThaiMoi(ThietBi.Quat, false), Assert.Single(nhan));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task UsbKhongGuiTrungQuaBroker(bool broker, bool phanHoi)
    {
        var m = new MachGia { DaKetNoi = broker, Esp32Online = false, QuaUsb = true, GuiDuoc = phanHoi };
        var (kq, _) = await GuiAsync(m, Ngan, ThietBi.DenPhongNgu, false, mock: broker);
        Assert.Equal(phanHoi ? KetQuaDieuKhien.DaXacNhan : KetQuaDieuKhien.KhongPhanHoi, kq);
        Assert.Equal((ThietBi.DenPhongNgu, false), Assert.Single(m.Usb));
        Assert.Equal(0, m.SoLanGui + m.SoLanGiaLap);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UsbKhoaQuatCaKhiGasMoiXuatHien(bool daKhoa)
    {
        var m = new MachGia { DaKetNoi = false, Esp32Online = false, QuaUsb = true, GuiDuoc = false, QuatBiKhoaGas = daKhoa };
        m.KhiGui = () => m.QuatBiKhoaGas = true;
        Assert.Equal(KetQuaDieuKhien.QuatBiKhoa, (await GuiAsync(m, Ngan, ThietBi.Quat, false)).Item1);
        Assert.Equal(daKhoa ? 0 : 1, m.Usb.Count);
        Assert.Equal(0, m.SoLanGui);
    }

    [Fact]
    public async Task MatCaHaiKhongGui()
    {
        var m = new MachGia { DaKetNoi = false, Esp32Online = false };
        Assert.Equal(KetQuaDieuKhien.MatKetNoi, (await GuiAsync(m, Ngan)).Item1);
        Assert.Empty(m.Usb);
        Assert.Equal(0, m.SoLanGui);
    }
    private sealed class MachGia : IMqttService, INhatKyLenhService, IRaVaoService
    {
        private EventHandler<TrangThaiMoi>? _coTrangThai;

        public Action? KhiGui { get; set; }
        public bool GuiDuoc { get; init; } = true;
        public bool? TrangThai { get; init; }
        public int SoLanGui { get; private set; }
        public int SoLanGiaLap { get; private set; }
        public List<NhatKyLenh> NhatKy { get; } = [];
        public int SoNguoiNghe => _coTrangThai?.GetInvocationList().Length ?? 0;
        public void Bao(ThietBi tb, bool bat) => _coTrangThai?.Invoke(this, new(tb, bat));

        public bool DaKetNoi { get; init; } = true;
        public bool QuaUsb { get; init; }
        public List<(ThietBi, bool)> Usb { get; } = [];
        public Task<bool> GuiUsbAsync(ThietBi tb, bool bat, CancellationToken ct)
        {
            Usb.Add((tb, bat));
            KhiGui?.Invoke();
            return Task.FromResult(GuiDuoc);
        }
        public bool Esp32Online { get; init; } = true;
        public TrangThaiCua Cua => TrangThaiCua.Dong;
        public bool QuatBiKhoaGas { get; set; }
        public MoiTruong? MoiTruongCuoi => null;
        public bool? TrangThaiThietBi(ThietBi thietBi) => TrangThai;
        public bool? TrangThaiTuEsp32(ThietBi thietBi) => TrangThai;
        public void GhiTrangThaiGiaLap(ThietBi thietBi, bool bat) => SoLanGiaLap++;
        public Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default)
        {
            SoLanGui++;
            KhiGui?.Invoke();
            return Task.FromResult(GuiDuoc);
        }
        public event EventHandler<TrangThaiMoi>? CoTrangThaiMoi { add => _coTrangThai += value; remove => _coTrangThai -= value; }
        public event EventHandler? TrangThaiDoi { add { } remove { } }
        public event EventHandler<KetQuaCuaEsp32>? CoKetQuaCua { add { } remove { } }
        public event EventHandler<KetQuaCuaEsp32>? CoKetQuaPin { add { } remove { } }
        public event EventHandler? CoDotNhap { add { } remove { } }

        public Task GhiAsync(NhatKyLenh dong)
        {
            NhatKy.Add(dong);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<LenhCuoi>> LenhCuoiThietBiAsync() => Task.FromResult<IReadOnlyList<LenhCuoi>>([]);
        public Task<IReadOnlyList<LanMoCua>> MoCuaGanDayAsync(int soLuong) => Task.FromResult<IReadOnlyList<LanMoCua>>([]);

        public Task GhiNguoiLaAsync(float doGiong) => Task.CompletedTask;
        public Task GhiAsync(LogRaVao dong) => Task.CompletedTask;
        public Task GhiCanhBaoAsync(CanhBao canhBao) => Task.CompletedTask;
        public Task<IReadOnlyList<SuKienGanDay>> GanDayAsync(int soDong) => Task.FromResult<IReadOnlyList<SuKienGanDay>>([]);
        public event EventHandler? CoSuKienMoi { add { } remove { } }
        public event EventHandler? CoNguoiLa { add { } remove { } }
    }
}
