using System.Text;
using Microsoft.EntityFrameworkCore;
using SmartHome.Models;

namespace SmartHome.Services.Data;

// CSDL SQLite. Thuc the trong Models/ khong gan attribute EF (test kien truc chan), cau hinh het o day.
// Tao bang bang EnsureCreated luc khoi dong, khong dung migration.
public class SmartHomeDbContext(DbContextOptions<SmartHomeDbContext> options) : DbContext(options)
{
    public DbSet<NguoiDung> NguoiDung => Set<NguoiDung>();
    public DbSet<KhuonMat> KhuonMat => Set<KhuonMat>();
    public DbSet<LogRaVao> LogRaVao => Set<LogRaVao>();
    public DbSet<NhatKyLenh> NhatKyLenh => Set<NhatKyLenh>();
    public DbSet<CanhBao> CanhBao => Set<CanhBao>();
    public DbSet<CamBien> CamBien => Set<CamBien>();
    public DbSet<CaiDat> CaiDat => Set<CaiDat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NguoiDung>(e =>
        {
            e.ToTable("nguoi_dung");
            e.HasIndex(x => x.TenDangNhap).IsUnique();
            e.Property(x => x.VaiTro).HasConversion<string>();
        });

        modelBuilder.Entity<KhuonMat>(e =>
        {
            e.ToTable("khuon_mat");
            e.HasIndex(x => new { x.NguoiDungId, x.ThuTu }).IsUnique();
            e.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.Cascade);
        });

        // Lich su giu lai khi xoa nguoi, chi bo lien ket
        modelBuilder.Entity<LogRaVao>(e =>
        {
            e.ToTable("log_ra_vao");
            e.Property(x => x.CachMo).HasConversion<string>();
            e.Property(x => x.KetQua).HasConversion<string>();
            e.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<NhatKyLenh>(e =>
        {
            e.ToTable("nhat_ky_lenh");
            e.Property(x => x.Nguon).HasConversion<string>();
            e.Property(x => x.ThietBi).HasConversion<string>();
            e.Property(x => x.KetQua).HasConversion<string>();
            e.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CanhBao>(e =>
        {
            e.ToTable("canh_bao");
            e.Property(x => x.Loai).HasConversion<string>();
        });

        modelBuilder.Entity<CamBien>().ToTable("cam_bien");
        modelBuilder.Entity<CaiDat>(e =>
        {
            e.ToTable("cai_dat");
            e.HasKey(x => x.Khoa);
        });

        DatTenCotSnakeCase(modelBuilder);
    }

    // TenDangNhap -> ten_dang_nhap cho moi cot
    private static void DatTenCotSnakeCase(ModelBuilder modelBuilder)
    {
        foreach (var thucThe in modelBuilder.Model.GetEntityTypes())
            foreach (var cot in thucThe.GetProperties())
                cot.SetColumnName(SnakeCase(cot.Name));
    }

    private static string SnakeCase(string ten)
    {
        var sb = new StringBuilder(ten.Length + 8);
        for (int i = 0; i < ten.Length; i++)
        {
            if (char.IsUpper(ten[i]) && i > 0) sb.Append('_');
            sb.Append(char.ToLowerInvariant(ten[i]));
        }
        return sb.ToString();
    }
}
