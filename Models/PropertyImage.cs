using System.ComponentModel.DataAnnotations;

namespace TheEstate.Models
{
    public class PropertyImage
    {
        public int Id { get; set; }

        public int? RentalPackageId { get; set; }
        public RentalPackage? RentalPackage { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string ImageUrl { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Category { get; set; } = "General"; // Mansion, Pool, Lawns, Rooms, Dining, Night

        public int DisplayOrder { get; set; } = 0;

        public bool IsCover { get; set; } = false;
    }
}
