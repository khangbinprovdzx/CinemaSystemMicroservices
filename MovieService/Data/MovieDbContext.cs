using Microsoft.EntityFrameworkCore;
using MovieService.Models;

namespace MovieService.Data
{
    public class MovieDbContext : DbContext
    {
        public MovieDbContext(DbContextOptions<MovieDbContext> options) : base(options) { }

        public DbSet<Movie> Movies { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<MovieGenre> MovieGenres { get; set; }
        public DbSet<Person> Persons { get; set; }
        public DbSet<MoviePerson> MoviePersons { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<MovieImage> MovieImages { get; set; }
        public DbSet<Favorite> Favorites { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ========== MovieGenre (Many-to-Many) ==========
            modelBuilder.Entity<MovieGenre>()
                .HasKey(mg => new { mg.MovieId, mg.GenreId });

            modelBuilder.Entity<MovieGenre>()
                .HasOne(mg => mg.Movie)
                .WithMany(m => m.MovieGenres)
                .HasForeignKey(mg => mg.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MovieGenre>()
                .HasOne(mg => mg.Genre)
                .WithMany(g => g.MovieGenres)
                .HasForeignKey(mg => mg.GenreId)
                .OnDelete(DeleteBehavior.Cascade);

            // ========== MoviePerson (Many-to-Many) ==========
            modelBuilder.Entity<MoviePerson>()
                .HasKey(mp => new { mp.MovieId, mp.PersonId, mp.Role });

            modelBuilder.Entity<MoviePerson>()
                .HasOne(mp => mp.Movie)
                .WithMany(m => m.MoviePersons)
                .HasForeignKey(mp => mp.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MoviePerson>()
                .HasOne(mp => mp.Person)
                .WithMany(p => p.MoviePersons)
                .HasForeignKey(mp => mp.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            // ========== Review ==========
            modelBuilder.Entity<Review>()
                .HasKey(r => r.ReviewId);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Movie)
                .WithMany(m => m.Reviews)
                .HasForeignKey(r => r.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Review>()
                .HasIndex(r => r.UserId);

            modelBuilder.Entity<Review>()
                .HasIndex(r => new { r.MovieId, r.UserId })
                .IsUnique();

            // ========== MovieImage ==========
            modelBuilder.Entity<MovieImage>()
                .HasKey(mi => mi.ImageId);

            modelBuilder.Entity<MovieImage>()
                .HasOne(mi => mi.Movie)
                .WithMany(m => m.MovieImages)
                .HasForeignKey(mi => mi.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            // ========== Favorite ==========
            modelBuilder.Entity<Favorite>()
                .HasKey(f => f.FavoriteId);

            modelBuilder.Entity<Favorite>()
                .HasOne(f => f.Movie)
                .WithMany(m => m.Favorites)
                .HasForeignKey(f => f.MovieId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);

            modelBuilder.Entity<Favorite>()
                .HasIndex(f => new { f.UserId, f.MovieId })
                .IsUnique();

            // ========== Indexes for Performance ==========
            modelBuilder.Entity<Movie>()
                .HasIndex(m => m.Status);

            modelBuilder.Entity<Movie>()
                .HasIndex(m => m.ReleaseDate);

            modelBuilder.Entity<Movie>()
                .HasIndex(m => m.IsDeleted);

            modelBuilder.Entity<Movie>()
                .HasIndex(m => m.Title);

            modelBuilder.Entity<Person>()
                .HasIndex(p => p.Name);

            modelBuilder.Entity<Review>()
                .HasIndex(r => r.CreatedAt);

            // ========== Query Filters (Soft Delete) ==========
            modelBuilder.Entity<Movie>()
                .HasQueryFilter(m => !m.IsDeleted);

            modelBuilder.Entity<Person>()
                .HasQueryFilter(p => !p.IsDeleted);

            modelBuilder.Entity<Review>()
                .HasQueryFilter(r => !r.IsDeleted);
        }
    }
}