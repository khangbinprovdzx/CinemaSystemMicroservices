using Microsoft.EntityFrameworkCore;
using TheaterService.Models;
using TheaterService.Enums;

namespace TheaterService.Data
{
    public class TheaterDbContext : DbContext
    {
        public TheaterDbContext(DbContextOptions<TheaterDbContext> options) : base(options) 
        { }

        public DbSet<Cinema> Cinemas { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<SeatType> SeatTypes { get; set; }
        public DbSet<SeatTemplate> SeatTemplates { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== INDEXES =====
            
            // Unique constraint: Mỗi phòng không thể có 2 ghế trùng vị trí
            modelBuilder.Entity<SeatTemplate>()
                .HasIndex(s => new { s.RoomId, s.SeatRow, s.SeatNumber })
                .IsUnique()
                .HasDatabaseName("IX_SeatTemplate_Room_Position");

            // Index cho tìm kiếm Cinema theo tên
            modelBuilder.Entity<Cinema>()
                .HasIndex(c => c.CinemaName)
                .HasDatabaseName("IX_Cinema_Name");

            // Index cho tìm kiếm Room theo CinemaId
            modelBuilder.Entity<Room>()
                .HasIndex(r => r.CinemaId)
                .HasDatabaseName("IX_Room_CinemaId");

            // ===== RELATIONSHIPS =====

            // Cinema -> Rooms (1-N)
            modelBuilder.Entity<Room>()
                .HasOne(r => r.Cinema)
                .WithMany(c => c.Rooms)
                .HasForeignKey(r => r.CinemaId)
                .OnDelete(DeleteBehavior.Cascade);

            // Room -> SeatTemplates (1-N)
            modelBuilder.Entity<SeatTemplate>()
                .HasOne(s => s.Room)
                .WithMany(r => r.SeatTemplates)
                .HasForeignKey(s => s.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            // SeatType -> SeatTemplates (1-N)
            modelBuilder.Entity<SeatTemplate>()
                .HasOne(s => s.SeatType)
                .WithMany(st => st.SeatTemplates)
                .HasForeignKey(s => s.SeatTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== ENUM CONVERSIONS =====
            modelBuilder.Entity<Room>()
                .Property(r => r.RoomType)
                .HasConversion<string>();

            // ===== DECIMAL PRECISION =====
            modelBuilder.Entity<SeatType>()
                .Property(st => st.ExtraPrice)
                .HasPrecision(18, 2);
        }
    }
}