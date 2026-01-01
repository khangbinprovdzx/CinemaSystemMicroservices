using Microsoft.EntityFrameworkCore;
using PaymentService.Models;

namespace PaymentService.Data
{
    public class PaymentDbContext : DbContext
    {
        public PaymentDbContext(DbContextOptions<PaymentDbContext> options)
            : base(options)
        {
        }

        public DbSet<Payment> Payments { get; set; }
        public DbSet<Invoice> Invoices { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ===== Payment configuration =====
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(p => p.PaymentId);

                entity.Property(p => p.Amount)
                    .HasPrecision(18, 2);

                entity.Property(p => p.PaymentStatus)
                    .HasDefaultValue("Pending");

                entity.HasIndex(p => p.BookingId);
                entity.HasIndex(p => p.UserId);
                entity.HasIndex(p => p.TransactionCode);
                entity.HasIndex(p => p.CorrelationId);
                entity.HasIndex(p => p.PaymentStatus);

                // One-to-One: Payment -> Invoice
                entity.HasOne(p => p.Invoice)
                      .WithOne(i => i.Payment)
                      .HasForeignKey<Invoice>(i => i.PaymentId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ===== Invoice configuration =====
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.HasKey(i => i.InvoiceId);

                entity.Property(i => i.TotalAmount)
                      .HasPrecision(18, 2);

                entity.HasIndex(i => i.InvoiceNumber)
                      .IsUnique();

                entity.HasIndex(i => i.BookingId);
                entity.HasIndex(i => i.UserId);
            });
        }
    }
}
