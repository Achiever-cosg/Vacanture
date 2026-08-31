using System;
using Microsoft.EntityFrameworkCore;
using dotnetapp.Models;

namespace dotnetapp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }

        public DbSet<User>? Users { get; set; }
        public DbSet<Resort>? Resorts { get; set; }
        public DbSet<Booking>? Bookings { get; set; }
        public DbSet<Review>? Reviews { get; set; }

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<User>(e =>
            {
                e.Property(u => u.Email).IsRequired().HasMaxLength(256);
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.Password).IsRequired();
                e.Property(u => u.UserName).IsRequired().HasMaxLength(128);
                e.Property(u => u.UserRole)
                    .IsRequired()
                    .HasConversion<string>()
                    .HasMaxLength(32);
            });

            b.Entity<Resort>(e =>
            {
                e.Property(r => r.ResortName).IsRequired().HasMaxLength(256);
                e.HasIndex(r => r.ResortName).IsUnique();
                e.Property(r => r.Price).IsRequired();
                e.Property(r => r.Capacity).IsRequired();
            });

            b.Entity<Booking>(e =>
            {
                e.Property(x => x.FromDate).IsRequired();
                e.Property(x => x.ToDate).IsRequired();
                e.Property(x => x.NoOfPersons).IsRequired();
                e.Property(x => x.Status).IsRequired().HasMaxLength(32);
                e.HasIndex(x => new { x.ResortId, x.FromDate, x.ToDate });
            });

            b.Entity<Review>(e =>
            {
                e.Property(r => r.Subject).HasMaxLength(256);
                e.Property(r => r.Rating).IsRequired();
            });

            base.OnModelCreating(b);
        }
    }
}
