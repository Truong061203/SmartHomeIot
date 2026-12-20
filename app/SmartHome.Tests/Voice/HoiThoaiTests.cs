using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Services.Mqtt;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels;

namespace SmartHome.Tests.Voice;

// Chạy cả hội thoại qua GiongNoiViewModel: mỗi câu là một lần bấm mic, "" là không nghe rõ
public class HoiThoaiTests
{
    [Theory]
    [InlineData("tắt đèn", false)]
    [InlineData("bật đèn", true)]
    public async Task CaHaiPhongChiApDungChoKhachVaNgu(string cau, bool bat)
    {
        var gia = new GiaLap(["cả hai phòng", cau, "cả hai phòng"]);
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        await vm.BamMicCommand.ExecuteAsync(null);
        await vm.BamMicCommand.ExecuteAsync(null);
        Assert.Empty(gia.DaGui);
        await vm.BamMicCommand.ExecuteAsync(null);
        Assert.Equal([ThietBi.DenPhongKhach, ThietBi.DenPhongNgu], gia.DaGui.Select(yc => yc.ThietBi));
        Assert.All(gia.DaGui, yc => Assert.Equal(bat, yc.Bat));
    }

    [Theory]
    [InlineData("tắt hết thiết bị", false)]
    [InlineData("tắt tất cả các cái thiết bị", false)]
    [InlineData("tắt tất cả thiết bị", true)]
    public async Task TatHetThietBiGiuQuatKhiKhoaGas(string cau, bool khoaGas)
    {
        var gia = new GiaLap([cau]) { QuatBiKhoaGas = khoaGas, KetQua = _ => KetQuaDieuKhien.DaXacNhan };
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        await vm.BamMicCommand.ExecuteAsync(null);
        ThietBi[] mongDoi = khoaGas
            ? [ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang]
            : [ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang, ThietBi.Quat];
        Assert.Equal(mongDoi, gia.DaGui.Select(yc => yc.ThietBi));
        Assert.All(gia.DaGui, yc => Assert.False(yc.Bat));
        if (khoaGas)
        {
            Assert.Equal("Đã tắt 3 đèn. Quạt vẫn chạy để thông gió", vm.TinNhan.Last().NoiDung);
            Assert.Equal(["tat_den", "khoa_quat"], gia.DaDoc);
        }
    }

    [Fact]
    public async Task KhongDocTrangThaiGiaLapNhuThongTinTuMach()
    {
        await using var mqtt = new MqttService(Options.Create(new CauHinhMqtt()), NullLogger<MqttService>.Instance);
        mqtt.GhiTrangThaiGiaLap(ThietBi.Quat, true);
        Assert.True(mqtt.TrangThaiThietBi(ThietBi.Quat));
        Assert.Null(mqtt.TrangThaiTuEsp32(ThietBi.Quat));
    }

    [Theory]
    [InlineData(true, true, "trang_thai_bat")]
    [InlineData(true, false, "trang_thai_tat")]
    [InlineData(true, null, "chua_ro_trang_thai")]
    [InlineData(false, true, "chua_ro_trang_thai")]
    public async Task HoiTrangThaiKhongGuiLenh(bool online, bool? bat, string tep)
    {
        var gia = new GiaLap(["đèn hành lang đang bật hay tắt"]) { Esp32Online = online, Bat = bat };
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        await vm.BamMicCommand.ExecuteAsync(null);
        Assert.Equal(tep, Assert.Single(gia.DaDoc));
        Assert.Empty(gia.DaGui);
    }

    [Theory]
    [InlineData(false, 0, "thieu")]
    [InlineData(true, 60, "thieu")]
    [InlineData(true, 1, "gas_canh_bao")]
    public async Task ChiDocGasKhiCoDuLieuMoi(bool online, int tuoi, string tep)
    {
        var gia = new GiaLap(["thế có ga không"])
        {
            Esp32Online = online,
            MoiTruongCuoi = new MoiTruong(28, 55, 2000, "CANH_BAO", DateTime.Now.AddSeconds(-tuoi)),
        };
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        await vm.BamMicCommand.ExecuteAsync(null);
        Assert.Equal(tep, Assert.Single(gia.DaDoc));
        Assert.Empty(gia.DaGui);
    }

    [Theory]
    [InlineData("đèn hành lang", "mở", ThietBi.DenHanhLang)]
    [InlineData("đèn phòng ngủ", "Mở đi!", ThietBi.DenPhongNgu)]
    [InlineData("đèn phòng khách", "mở", ThietBi.DenPhongKhach)]
    [InlineData("quạt", "mở đi", ThietBi.Quat)]
    public async Task MoDungThietBiDangHoi(string ten, string dap, ThietBi tb)
    {
        var (gia, _) = await NoiAsync(dap, ten, dap, dap);
        var lenh = Assert.Single(gia.DaGui);
        Assert.Equal((tb, true), (lenh.ThietBi, lenh.Bat));
    }

    [Theory]
    [InlineData("bật đèn", "không ngủ", true)]
    [InlineData("tắt đèn", "đèn không ngủ nhé", false)]
    public async Task TenPhongMoHoPhaiHoiLai(string cau, string dap, bool bat)
    {
        var (gia, app) = await NoiAsync(cau, dap, "phòng khách");
        Assert.StartsWith(LanHai, app[1]);
        var lenh = Assert.Single(gia.DaGui);
        Assert.Equal((ThietBi.DenPhongKhach, bat), (lenh.ThietBi, lenh.Bat));
    }

    [Fact]
    public async Task KhongMoCaNhomHoacGhepSauHuy()
    {
        var (gia, _) = await NoiAsync("tất cả đèn", "mở đi", "thôi", "quạt", "hủy", "mở");
        Assert.Empty(gia.DaGui);
    }

    [Fact]
    public async Task HoiThieuPhongChiDocTrangThai()
    {
        var (gia, _) = await NoiAsync("đèn có đang bật không", "phòng khách", "tắt");
        Assert.Equal("hoi_trang_thai", gia.DaDoc[0]);
        Assert.Equal("chua_ro_trang_thai", gia.DaDoc[1]);
        Assert.Empty(gia.DaGui);
    }

    [Fact]
    public async Task ViTriKhongHoTroKhongGiuLenhCu()
    {
        var (gia, _) = await NoiAsync("tắt đèn", "ngoài sân", "phòng khách");
        Assert.Contains("chua_ho_tro", gia.DaDoc);
        Assert.Empty(gia.DaGui);
    }

    [Theory]
    [InlineData("bật", true)]
    [InlineData("tắt", false)]
    public async Task NgheGiongQuatPhaiHoiTruocKhiGui(string dap, bool bat)
    {
        var (gia, app) = await NoiAsync("vượt qua");
        Assert.Empty(gia.DaGui);
        Assert.StartsWith("Bạn muốn bật hay tắt quạt", app[0]);
        Assert.Equal("hoi_quat", gia.DaDoc.Single());

        (gia, _) = await NoiAsync("bật qua", dap);
        var lenh = Assert.Single(gia.DaGui);
        Assert.Equal((ThietBi.Quat, bat), (lenh.ThietBi, lenh.Bat));
    }

    [Fact]
    public async Task NgheGiongQuatKhongHoiMai()
    {
        var (gia, app) = await NoiAsync("bật qua", "vượt qua", "phát quà", "tắt");
        Assert.Empty(gia.DaGui);
        Assert.Single(app, t => t.StartsWith(LanHai, StringComparison.Ordinal));
    }

    private const string LanHai = "Tôi chưa nghe rõ.";

    private static async Task<(GiaLap Gia, string[] App)> NoiAsync(params string[] cau)
    {
        var gia = new GiaLap(cau);
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        foreach (var _ in cau) await vm.BamMicCommand.ExecuteAsync(null);
        Assert.Equal(TrangThaiMic.Ranh, vm.TrangThai);
        return (gia, vm.TinNhan.Where(t => !t.CuaNguoiDung).Select(t => t.NoiDung).ToArray());
    }

    [Theory]
    [InlineData("tắc")]
    [InlineData("bệnh", "tắt đi")]
    [InlineData("", "tắt")]
    [InlineData("đèn", "tắt đèn")]
    public async Task TraLoiDungThiGuiMotLenh(params string[] traLoi)
    {
        var (gia, app) = await NoiAsync(["đèn hành lang", .. traLoi]);
        var lenh = Assert.Single(gia.DaGui);
        Assert.Equal((ThietBi.DenHanhLang, false, NguonLenh.Voice), (lenh.ThietBi, lenh.Bat, lenh.Nguon));
        Assert.Equal("Đã gửi lệnh tắt", app[^1]);
        Assert.Equal(traLoi.Length - 1, app.Count(t => t.StartsWith(LanHai, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task HoiLaiTenPhongGiuHanhDong()
    {
        var (gia, app) = await NoiAsync("bật đèn", "phòng bếp", "phong cách");
        Assert.Equal((ThietBi.DenPhongKhach, true), (gia.DaGui.Single().ThietBi, gia.DaGui.Single().Bat));
        Assert.StartsWith($"{LanHai} Bạn muốn bật đèn phòng nào?", app[1]);
        Assert.Equal("Đã gửi lệnh bật", app[^1]);
    }

    [Theory]
    [InlineData("bệnh", "có")]
    [InlineData("", "")]
    public async Task HongHaiLanThiThoi(string lan1, string lan2)
    {
        var (gia, app) = await NoiAsync("đèn hành lang", lan1, lan2, "tắt");
        Assert.Empty(gia.DaGui);
        Assert.Single(app, t => t.StartsWith(LanHai, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("hủy")]
    [InlineData("thôi")]
    [InlineData("không")]
    public async Task HuyXoaNguCanh(string huy)
    {
        var (gia, app) = await NoiAsync("đèn hành lang", huy, "tắt");
        Assert.Empty(gia.DaGui);
        Assert.Contains("da_huy", gia.DaDoc);
        Assert.Equal("Đã hủy, không gửi lệnh nào.", app[1]);
        // Hủy được cả ở lần hỏi lại thứ hai
        (gia, _) = await NoiAsync("đèn hành lang", "bệnh", huy, "tắt");
        Assert.Empty(gia.DaGui);
    }

    [Fact]
    public async Task LenhMoiXoaNguCanhCu()
    {
        var (gia, _) = await NoiAsync("đèn hành lang", "bật quạt", "tắt");
        Assert.Equal((ThietBi.Quat, true), (gia.DaGui.Single().ThietBi, gia.DaGui.Single().Bat));

        // Câu hỏi mới được quyền hỏi lại một lần của riêng nó
        (gia, var app) = await NoiAsync("đèn hành lang", "bệnh", "đèn phòng ngủ", "bệnh", "tắt");
        Assert.Equal(ThietBi.DenPhongNgu, gia.DaGui.Single().ThietBi);
        Assert.Equal(2, app.Count(t => t.StartsWith(LanHai, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task MoCuaVanBiChanKhiDangHoi()
    {
        var (gia, app) = await NoiAsync("đèn hành lang", "mở cửa", "bật");
        Assert.Empty(gia.DaGui);
        Assert.Equal(0, gia.SoLanMoCua);
        Assert.Equal((ThietBi.Cua, KetQuaLenh.Chan), (gia.NhatKy.Single().ThietBi, gia.NhatKy.Single().KetQua));
        Assert.StartsWith("Giọng nói không thể mở cửa", app[1]);
    }

    // Đèn phòng khách và quạt trả kết quả khác nhau; chip chỉ nêu đúng thiết bị mà câu đang nói tới
    [Theory]
    [InlineData(KetQuaDieuKhien.DaXacNhan, KetQuaDieuKhien.DaXacNhan, "Đã bật, ESP32 đã xác nhận", 2, "bat_nhom")]
    [InlineData(KetQuaDieuKhien.DaXacNhan, KetQuaDieuKhien.DaSan, "Đã bật, ESP32 đã xác nhận", 2, "bat_nhom")]
    [InlineData(KetQuaDieuKhien.DaSan, KetQuaDieuKhien.DaSan, "Thiết bị đang bật sẵn", 2, "bat_nhom")]
    [InlineData(KetQuaDieuKhien.DaGui, KetQuaDieuKhien.DaXacNhan, "Đã gửi lệnh bật", 2, "bat_nhom")]
    [InlineData(KetQuaDieuKhien.DaXacNhan, KetQuaDieuKhien.KhongPhanHoi, "Đã gửi lệnh nhưng ESP32 chưa xác nhận", 1, "bat_nhom")]
    [InlineData(KetQuaDieuKhien.DaXacNhan, KetQuaDieuKhien.MatKetNoi, "Chỉ gửi được một phần lệnh. Đã gửi tới", 1, "mot_phan")]
    [InlineData(KetQuaDieuKhien.MatKetNoi, KetQuaDieuKhien.MatKetNoi, "Mất kết nối tới ESP32, chưa gửi được lệnh", 0, "mat_ket_noi")]
    public async Task CauPhanHoiTheoXacNhanEsp32(KetQuaDieuKhien den, KetQuaDieuKhien quat, string cau, int soTen, string tep)
    {
        var gia = new GiaLap(["bật đèn phòng khách và quạt"]) { KetQua = tb => tb == ThietBi.Quat ? quat : den };
        using var vm = new GiongNoiViewModel(new(gia, gia, gia, gia, gia), gia, gia, NullLogger<GiongNoiViewModel>.Instance);
        await vm.BamMicCommand.ExecuteAsync(null);
        var tin = vm.TinNhan.Last();
        Assert.Equal(cau, tin.NoiDung);
        Assert.Equal(soTen, tin.Chip?.Count ?? 0);
        Assert.Equal(tep, Assert.Single(gia.DaDoc));
        Assert.Equal(2, gia.DaGui.Count);
    }

    private sealed class GiaLap(string[] cau) : IGhiAmService, INhanDangGiongNoiService, IDieuPhoiService,
        IMqttService, ILoaService, INhatKyLenhService, IPhienDangNhap
    {
        private readonly Queue<string> _cau = new(cau);
        public List<YeuCauDieuKhien> DaGui { get; } = [];
        public List<NhatKyLenh> NhatKy { get; } = [];
        public Func<ThietBi, KetQuaDieuKhien> KetQua { get; init; } = _ => KetQuaDieuKhien.DaGui;
        public int SoLanMoCua { get; private set; }

        public bool CoMicro => true;
        public Task<float[]> GhiAsync() => Task.FromResult(new float[16000]);
        public void Dung() { }
        public event EventHandler<float>? MucAmThanhDoi { add { } remove { } }

        public bool CoModel => true;
        public Task LamNongAsync() => Task.CompletedTask;
        public Task<string?> ChuyenThanhChuAsync(float[] mauThanh, CancellationToken ct = default) =>
            Task.FromResult<string?>(_cau.Dequeue());

        public bool CheDoMock => false;
        public event EventHandler<SuKienMoCua>? CoKetQuaMoCua { add { } remove { } }
        public Task<PhanHoiMoCua> MoCuaAsync(YeuCauMoCua yeuCau, CancellationToken ct = default)
        {
            SoLanMoCua++;
            throw new InvalidOperationException("Giọng nói không được gọi mở cửa");
        }
        public Task<KetQuaDieuKhien> DieuKhienAsync(YeuCauDieuKhien yeuCau, CancellationToken ct = default)
        {
            DaGui.Add(yeuCau);
            return Task.FromResult(KetQua(yeuCau.ThietBi));
        }

        public bool DaKetNoi => true;
        public bool Esp32Online { get; init; } = true;
        public TrangThaiCua Cua => TrangThaiCua.Dong;
        public bool QuatBiKhoaGas { get; init; }
        public MoiTruong? MoiTruongCuoi { get; init; }
        public bool? Bat { get; init; }
        public bool? TrangThaiThietBi(ThietBi thietBi) => true;
        public bool? TrangThaiTuEsp32(ThietBi thietBi) => thietBi == ThietBi.DenHanhLang ? Bat : null;
        public void GhiTrangThaiGiaLap(ThietBi thietBi, bool bat) { }
        public Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default) =>
            throw new InvalidOperationException("Giọng nói không được gửi MQTT thẳng");
        public event EventHandler? TrangThaiDoi { add { } remove { } }
        public event EventHandler<TrangThaiMoi>? CoTrangThaiMoi { add { } remove { } }
        public event EventHandler<KetQuaCuaEsp32>? CoKetQuaCua { add { } remove { } }
        public event EventHandler<KetQuaCuaEsp32>? CoKetQuaPin { add { } remove { } }
        public event EventHandler? CoDotNhap { add { } remove { } }

        public List<string> DaDoc { get; } = [];
        public Task PhatAsync(IReadOnlyList<string> cacDoan, CancellationToken ct)
        {
            DaDoc.AddRange(cacDoan);
            return Task.CompletedTask;
        }

        public Task GhiAsync(NhatKyLenh dong)
        {
            NhatKy.Add(dong);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<LenhCuoi>> LenhCuoiThietBiAsync() => Task.FromResult<IReadOnlyList<LenhCuoi>>([]);
        public Task<IReadOnlyList<LanMoCua>> MoCuaGanDayAsync(int soLuong) => Task.FromResult<IReadOnlyList<LanMoCua>>([]);

        public NguoiDungPhien? HienTai { get; } = new(1, "admin", "Admin", VaiTro.Admin);
        public void Dat(NguoiDungPhien? nguoiDung) { }
        public event EventHandler? ThayDoi { add { } remove { } }
    }
}
