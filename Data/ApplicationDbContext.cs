using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TheEstate.Models;

namespace TheEstate.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<RentalPackage> RentalPackages => Set<RentalPackage>();
        public DbSet<Facility> Facilities => Set<Facility>();
        public DbSet<PackageFacility> PackageFacilities => Set<PackageFacility>();
        public DbSet<PropertyImage> PropertyImages => Set<PropertyImage>();
        public DbSet<AddonService> AddonServices => Set<AddonService>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<BookingService> BookingServices => Set<BookingService>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<BlockedDate> BlockedDates => Set<BlockedDate>();
        public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
        public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // PackageFacility Many-to-Many
            builder.Entity<PackageFacility>()
                .HasKey(pf => new { pf.RentalPackageId, pf.FacilityId });

            builder.Entity<PackageFacility>()
                .HasOne(pf => pf.RentalPackage)
                .WithMany(p => p.PackageFacilities)
                .HasForeignKey(pf => pf.RentalPackageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PackageFacility>()
                .HasOne(pf => pf.Facility)
                .WithMany(f => f.PackageFacilities)
                .HasForeignKey(pf => pf.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);

            // Booking to Package
            builder.Entity<Booking>()
                .HasOne(b => b.RentalPackage)
                .WithMany(p => p.Bookings)
                .HasForeignKey(b => b.RentalPackageId)
                .OnDelete(DeleteBehavior.Restrict);

            // Booking to User
            builder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Booking to BookingServices
            builder.Entity<BookingService>()
                .HasOne(bs => bs.Booking)
                .WithMany(b => b.BookingServices)
                .HasForeignKey(bs => bs.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<BookingService>()
                .HasOne(bs => bs.AddonService)
                .WithMany(s => s.BookingServices)
                .HasForeignKey(bs => bs.AddonServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment to Booking
            builder.Entity<Payment>()
                .HasOne(p => p.Booking)
                .WithMany(b => b.Payments)
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            // Review
            builder.Entity<Review>()
                .HasOne(r => r.RentalPackage)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.RentalPackageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Review>()
                .HasOne(r => r.Booking)
                .WithMany()
                .HasForeignKey(r => r.BookingId)
                .OnDelete(DeleteBehavior.SetNull);

            // BlockedDate
            builder.Entity<BlockedDate>()
                .HasOne(b => b.RentalPackage)
                .WithMany(p => p.BlockedDates)
                .HasForeignKey(b => b.RentalPackageId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
