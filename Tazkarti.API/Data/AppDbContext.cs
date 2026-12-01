using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Models.Entities;

namespace Tazkarti.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Seat> Seats { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<BookingSeat> BookingSeats { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            // emails are stored lowercase, so a plain unique index is enough
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.EventId);
            entity.Property(e => e.Title).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(150).IsRequired();
            entity.Property(e => e.ImageUrl).HasMaxLength(2048);
            entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.TicketPrice).HasPrecision(10, 2);

            entity.HasIndex(e => e.Title);
            entity.HasIndex(e => e.Location);
            entity.HasIndex(e => e.EventDate);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.Category);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Events_TicketPrice", "\"TicketPrice\" >= 0");
                t.HasCheckConstraint("CK_Events_TotalRows", "\"TotalRows\" BETWEEN 1 AND 26");
                t.HasCheckConstraint("CK_Events_SeatsPerRow", "\"SeatsPerRow\" BETWEEN 1 AND 100");
            });
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasKey(s => s.SeatId);
            entity.Property(s => s.RowLabel).HasMaxLength(5).IsRequired();
            entity.Property(s => s.Version).IsRowVersion();

            entity.HasIndex(s => new { s.EventId, s.RowLabel, s.SeatNumber }).IsUnique();
            entity.HasIndex(s => s.IsBooked);

            entity.HasOne(s => s.Event)
                .WithMany(e => e.Seats)
                .HasForeignKey(s => s.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t => t.HasCheckConstraint("CK_Seats_SeatNumber", "\"SeatNumber\" > 0"));
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.BookingId);
            entity.Property(b => b.TotalPrice).HasPrecision(10, 2);
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);

            entity.HasIndex(b => b.Status);

            entity.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t => t.HasCheckConstraint("CK_Bookings_TotalPrice", "\"TotalPrice\" >= 0"));
        });

        modelBuilder.Entity<BookingSeat>(entity =>
        {
            entity.HasKey(bs => new { bs.BookingId, bs.SeatId });

            entity.HasOne(bs => bs.Booking)
                .WithMany(b => b.BookingSeats)
                .HasForeignKey(bs => bs.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(bs => bs.Seat)
                .WithMany(s => s.BookingSeats)
                .HasForeignKey(bs => bs.SeatId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
