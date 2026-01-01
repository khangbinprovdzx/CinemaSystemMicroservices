using Microsoft.EntityFrameworkCore;
using BookingService.Models;

namespace BookingService.Data
{
    public class BookingDbContext : DbContext
    {
        public BookingDbContext(DbContextOptions<BookingDbContext> options)
            : base(options) { }

        public DbSet<Booking> Bookings { get; set; }
        public DbSet<BookingDetail> BookingDetails { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<PaymentHistory> PaymentHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== BOOKING =====
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(b => b.BookingId);

                // Indexes cho performance
                entity.HasIndex(b => b.UserId);
                entity.HasIndex(b => b.ShowtimeId);
                entity.HasIndex(b => b.Status);
                entity.HasIndex(b => b.PaymentStatus);
                entity.HasIndex(b => b.BookingDate);
                entity.HasIndex(b => b.ExpiresAt);

                entity.HasIndex(b => b.PaymentTransactionId);
                
                // Relationships
                entity.HasMany(b => b.BookingDetails)
                    .WithOne(bd => bd.Booking)
                    .HasForeignKey(bd => bd.BookingId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasMany(b => b.Tickets)
                    .WithOne(t => t.Booking)
                    .HasForeignKey(t => t.BookingId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasMany(b => b.PaymentHistories)
                    .WithOne(ph => ph.Booking)
                    .HasForeignKey(ph => ph.BookingId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Decimal precision
                entity.Property(b => b.TotalPrice)
                    .HasPrecision(18, 2);
            });

            // ===== BOOKING DETAIL =====
            modelBuilder.Entity<BookingDetail>(entity =>
            {
                entity.HasKey(bd => bd.BookingDetailId);

                // Indexes
                entity.HasIndex(bd => bd.BookingId);
                entity.HasIndex(bd => bd.ShowtimeSeatId);

                // Decimal precision
                entity.Property(bd => bd.BasePrice).HasPrecision(18, 2);
                entity.Property(bd => bd.ExtraPrice).HasPrecision(18, 2);
                entity.Property(bd => bd.FinalPrice).HasPrecision(18, 2);
            });

            // ===== TICKET =====
            modelBuilder.Entity<Ticket>(entity =>
            {
                entity.HasKey(t => t.TicketId);

                // Indexes
                entity.HasIndex(t => t.BookingId);
                entity.HasIndex(t => t.TicketCode).IsUnique();
                entity.HasIndex(t => t.Status);
                entity.HasIndex(t => t.ShowtimeId);
                entity.HasIndex(t => t.UserEmail);

                // Decimal precision
                entity.Property(t => t.Price).HasPrecision(18, 2);
            });

            // ===== PAYMENT HISTORY =====
            modelBuilder.Entity<PaymentHistory>(entity =>
            {
                entity.HasKey(ph => ph.PaymentHistoryId);

                // Indexes
                entity.HasIndex(ph => ph.BookingId);
                entity.HasIndex(ph => ph.PaymentStatus);
                entity.HasIndex(ph => ph.TransactionId);

                // Decimal precision
                entity.Property(ph => ph.Amount).HasPrecision(18, 2);
            });

            // ===== RELATIONSHIPS =====

            // Booking 1 - N BookingDetails
            modelBuilder.Entity<Booking>()
                .HasMany(b => b.BookingDetails)
                .WithOne(bd => bd.Booking)
                .HasForeignKey(bd => bd.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            // Booking 1 - N Tickets
            modelBuilder.Entity<Booking>()
                .HasMany(b => b.Tickets)
                .WithOne(t => t.Booking)
                .HasForeignKey(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            // Booking 1 - N PaymentHistories
            modelBuilder.Entity<Booking>()
                .HasMany(b => b.PaymentHistories)
                .WithOne(ph => ph.Booking)
                .HasForeignKey(ph => ph.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}