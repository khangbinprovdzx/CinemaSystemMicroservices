using Microsoft.EntityFrameworkCore;
using ShowtimeService.Models;

namespace ShowtimeService.Data
{
    public class ShowtimeDbContext : DbContext
    {
        public ShowtimeDbContext(DbContextOptions<ShowtimeDbContext> options)
            : base(options) { }

        public DbSet<Showtime> Showtimes { get; set; }
        public DbSet<ShowtimeSeat> ShowtimeSeats { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== SHOWTIME CONFIGURATION =====

            modelBuilder.Entity<Showtime>(entity =>
            {
                // Index cho query phổ biến
                entity.HasIndex(e => e.MovieId)
                    .HasDatabaseName("IX_Showtime_MovieId");

                entity.HasIndex(e => e.RoomId)
                    .HasDatabaseName("IX_Showtime_RoomId");

                entity.HasIndex(e => e.CinemaId)
                    .HasDatabaseName("IX_Showtime_CinemaId");

                entity.HasIndex(e => e.StartTime)
                    .HasDatabaseName("IX_Showtime_StartTime");

                entity.HasIndex(e => e.Status)
                    .HasDatabaseName("IX_Showtime_Status");

                // Composite index cho query "phim + ngày + rạp"
                entity.HasIndex(e => new { e.MovieId, e.StartTime, e.CinemaId })
                    .HasDatabaseName("IX_Showtime_Movie_Time_Cinema");

                // Composite index cho query "phòng + thời gian" (check conflict)
                entity.HasIndex(e => new { e.RoomId, e.StartTime, e.EndTime })
                    .HasDatabaseName("IX_Showtime_Room_TimeRange");

                // Default values
                entity.Property(e => e.Status)
                    .HasDefaultValue("Active");

                entity.Property(e => e.SoldSeats)
                    .HasDefaultValue(0);

                entity.Property(e => e.ReservedSeats)
                    .HasDefaultValue(0);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                entity.Property(e => e.UpdatedAt)
                    .HasDefaultValueSql("GETDATE()");
            });

            // ===== SHOWTIME SEAT CONFIGURATION =====

            modelBuilder.Entity<ShowtimeSeat>(entity =>
            {
                // Relationship
                entity.HasOne(e => e.Showtime)
                    .WithMany(s => s.ShowtimeSeats)
                    .HasForeignKey(e => e.ShowtimeId)
                    .OnDelete(DeleteBehavior.Cascade); // Xóa showtime → xóa tất cả seats

                // Index cho query ghế
                entity.HasIndex(e => e.ShowtimeId)
                    .HasDatabaseName("IX_ShowtimeSeat_ShowtimeId");

                entity.HasIndex(e => e.SeatTemplateId)
                    .HasDatabaseName("IX_ShowtimeSeat_SeatTemplateId");

                entity.HasIndex(e => e.Status)
                    .HasDatabaseName("IX_ShowtimeSeat_Status");

                entity.HasIndex(e => e.ReservedByUserId)
                    .HasDatabaseName("IX_ShowtimeSeat_ReservedByUserId");

                entity.HasIndex(e => e.BookingId)
                    .HasDatabaseName("IX_ShowtimeSeat_BookingId");

                // Composite index cho query "showtime + status"
                entity.HasIndex(e => new { e.ShowtimeId, e.Status })
                    .HasDatabaseName("IX_ShowtimeSeat_Showtime_Status");

                // Unique constraint: Trong 1 showtime không có 2 ghế trùng SeatTemplateId
                entity.HasIndex(e => new { e.ShowtimeId, e.SeatTemplateId })
                    .IsUnique()
                    .HasDatabaseName("IX_ShowtimeSeat_Showtime_SeatTemplate_Unique");

                // Default values
                entity.Property(e => e.Status)
                    .HasDefaultValue("Available");

                entity.Property(e => e.SeatExtraPrice)
                    .HasDefaultValue(0);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                entity.Property(e => e.UpdatedAt)
                    .HasDefaultValueSql("GETDATE()");
            });
        }
    }
}