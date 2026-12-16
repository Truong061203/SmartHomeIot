using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SmartHome.Models;
using SmartHome.Services.Data;

namespace SmartHome.Tests.Data;

// SQLite trong bo nho: giu ket noi mo suot test, moi DbContext dung chung ket noi nay.
public sealed class SmartHomeDbContextTests : IDisposable
{
    private readonly SqliteConnection _ketNoi = new("Data Source=:memory:");
    private readonly DbContextOptions<SmartHomeDbContext> _tuyChon;

    public SmartHomeDbContextTests()
    {
        _ketNoi.Open();
        _tuyChon = new DbContextOptionsBuilder<SmartHomeDbContext>().UseSqlite(_ketNoi).Options;
        using var db = new SmartHomeDbContext(_tuyChon);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _ketNoi.Dispose();

    [Fact]
    public void ThemNguoiVaMat_DocLaiDung()
    {
        int id = ThemNguoiCoMat();

        using var db = new SmartHomeDbContext(_tuyChon);
        var nguoi = db.NguoiDung.Single(x => x.Id == id);
        var mat = db.KhuonMat.Single(x => x.NguoiDungId == id);
        Assert.Equal("truong", nguoi.TenDangNhap);
        Assert.Equal(VaiTro.Admin, nguoi.VaiTro);
        Assert.Equal(2048, mat.Embedding.Length);
        Assert.Equal(1, mat.ThuTu);
    }

    [Fact]
    public void XoaNguoi_XoaMatTheo()
    {
        int id = ThemNguoiCoMat();

        // Xoa bang SQL de kiem tra khoa ngoai trong DB, khong phai EF tu xoa
        using (var db = new SmartHomeDbContext(_tuyChon))
            db.NguoiDung.Where(x => x.Id == id).ExecuteDelete();

        using var dbDoc = new SmartHomeDbContext(_tuyChon);
        Assert.Empty(dbDoc.KhuonMat);
    }

    [Fact]
    public void Enum_LuuDangChuoi()
    {
        ThemNguoiCoMat();

        using var lenh = _ketNoi.CreateCommand();
        lenh.CommandText = "SELECT vai_tro FROM nguoi_dung";
        Assert.Equal("Admin", lenh.ExecuteScalar());
    }

    private int ThemNguoiCoMat()
    {
        using var db = new SmartHomeDbContext(_tuyChon);
        var nguoi = new NguoiDung
        {
            TenDangNhap = "truong", MatKhauBam = "x", HoTen = "Trường",
            VaiTro = VaiTro.Admin, DuocMoCua = true, NgayTao = DateTime.Now,
        };
        db.NguoiDung.Add(nguoi);
        db.SaveChanges();
        db.KhuonMat.Add(new KhuonMat
        {
            NguoiDungId = nguoi.Id, ThuTu = 1, Embedding = new byte[2048],
            AnhMau = "faces/truong/01.jpg", NgayTao = DateTime.Now,
        });
        db.SaveChanges();
        return nguoi.Id;
    }
}
