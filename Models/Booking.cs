using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TheEstate.Models
{
    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Completed
    }

    public class Booking
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string BookingReference { get; set; } = string.Empty; // e.g., EST-2026-AB12C

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        [Required]
        public int RentalPackageId { get; set; }
        public RentalPackage? RentalPackage { get; set; }

        [Required, MaxLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required, Phone, MaxLength(30)]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required]
        public DateTime CheckInDate { get; set; }

        [Required]
        public DateTime CheckOutDate { get; set; }

        [MaxLength(100)]
        public string? TimeSlot { get; set; } // For 4-hour slots

        public int NumberOfGuests { get; set; } = 1;

        public int DurationDaysOrNights { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ExtraGuestsAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ServicesAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxRate { get; set; } = 18.00m; // 18% GST

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [MaxLength(1000)]
        public string? SpecialRequests { get; set; }

        [MaxLength(500)]
        public string? CancellationReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public List<BookingService> BookingServices { get; set; } = new();
        public List<Payment> Payments { get; set; } = new();
    }
}
