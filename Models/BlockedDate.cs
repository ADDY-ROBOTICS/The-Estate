using System.ComponentModel.DataAnnotations;

namespace TheEstate.Models
{
    public class BlockedDate
    {
        public int Id { get; set; }

        // If null, the entire estate is blocked
        public int? RentalPackageId { get; set; }
        public RentalPackage? RentalPackage { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [MaxLength(200)]
        public string Reason { get; set; } = "Maintenance / Private Reservation";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
