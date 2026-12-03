
using DichVuTheoDoi.Models;
using Microsoft.EntityFrameworkCore;

namespace DichVuTheoDoi.Data;

public class BuuGuiDbContext : DbContext
{
    public BuuGuiDbContext(DbContextOptions<BuuGuiDbContext> options)
        : base(options)
    {
    }

    public DbSet<BuuGui> BuuGuis => Set<BuuGui>(); // DbSet<BuuGui>: Đại diện bảng lưu thông tin bưu gửi

    public DbSet<LichSuBuuGui> LichSuBuuGuis => Set<LichSuBuuGui>(); // DbSet<LichSuBuuGui>: Đại diện bảng lịch sử

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cau hinh bang BuuGuis
        modelBuilder.Entity<BuuGui>(entity =>
        {
            entity.ToTable("BuuGuis");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.MaVanDon)
                .IsUnique(); // Bảo đảm mỗi mã vận đơn là duy nhất

            entity.Property(x => x.MaVanDon)
                .IsRequired()
                .HasMaxLength(50); // Mã vận đơn có độ dài tối đa 50 ký tự

            entity.Property(x => x.NguoiGui)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.NguoiNhan)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.DiaDiemHienTai)
                .HasMaxLength(300);

            entity.Property(x => x.TrangThai)
                .HasConversion<string>()
                .HasMaxLength(20);
        });

        // Cau hinh bang LichSuBuuGuis
        modelBuilder.Entity<LichSuBuuGui>(entity =>
        {
            entity.ToTable("LichSuBuuGuis");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.MaVanDon)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.DiaDiem)
                .IsRequired()
                .HasMaxLength(300);

            entity.Property(x => x.TrangThai)
                .HasConversion<string>() // Lưu trạng thái bằng đúng tên Created, InTransit, AtHub, Delivered, Failed
                .HasMaxLength(20);

            entity.Property(x => x.GhiChu)
                .HasMaxLength(500);

            entity.HasOne<BuuGui>()
                .WithMany()
                .HasForeignKey(x => x.MaVanDon) // Khóa ngoại MaVanDon liên kết lịch sử với bưu gửi tương ứng
                .HasPrincipalKey(x => x.MaVanDon)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
