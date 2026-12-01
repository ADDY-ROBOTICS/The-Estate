using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TheEstate.Models
{
    public enum PricingType
    {
        PerDay,
        PerNight,
        Per4Hours
    }

    public enum RentalCategory
    {
        EntireProperty,
        Mansion,
        OutdoorFacility,
        Room
    }

    public class RentalPackage
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Tagline { get; set; } = string.Empty;

        [Required]
        public string ShortDescription { get; set; } = string.Empty;

        public string FullDescription { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(100, 1000000)]
        public decimal PriceInINR { get; set; }

        public PricingType PricingType { get; set; } = PricingType.PerDay;

        public RentalCategory Category { get; set; } = RentalCategory.EntireProperty;

        public int MaxGuests { get; set; } = 20;

        public int BaseGuests { get; set; } = 10;

        [Column(TypeName = "decimal(18,2)")]
        public decimal ExtraGuestFee { get; set; } = 1000;

        public int BedroomCount { get; set; } = 0;

        public int BathroomCount { get; set; } = 0;

        public int SizeSqFt { get; set; } = 0;

        [MaxLength(50)]
        public string CheckInTime { get; set; } = "14:00";

        [MaxLength(50)]
        public string CheckOutTime { get; set; } = "11:00";

        [Required]
        public string ImageUrl { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public bool IsFeatured { get; set; } = false;

        public int DisplayOrder { get; set; } = 0;

        // Navigation properties
        public List<PackageFacility> PackageFacilities { get; set; } = new();
        public List<PropertyImage> Images { get; set; } = new();
        public List<Booking> Bookings { get; set; } = new();
        public List<Review> Reviews { get; set; } = new();
        public List<BlockedDate> BlockedDates { get; set; } = new();

        [NotMapped]
        public string PricingUnitDisplay => PricingType switch
        {
            PricingType.PerDay => "/ day",
            PricingType.PerNight => "/ night",
            PricingType.Per4Hours => "/ 4 hours",
            _ => "/ day"
        };
    }
}
