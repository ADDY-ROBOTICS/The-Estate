using System.ComponentModel.DataAnnotations;

namespace TheEstate.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int RentalPackageId { get; set; }
        public RentalPackage? RentalPackage { get; set; }

        public int? BookingId { get; set; }
        public Booking? Booking { get; set; }

        [Required, MaxLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? CustomerCity { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [Required, MaxLength(1000)]
        public string Comment { get; set; } = string.Empty;

        public DateTime StayDate { get; set; } = DateTime.UtcNow.AddMonths(-1);

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsApproved { get; set; } = true;
    }
}
