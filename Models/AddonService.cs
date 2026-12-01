using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TheEstate.Models
{
    public enum AddonPricingUnit
    {
        PerStay,
        PerPerson,
        PerHour,
        PerBed
    }

    public class AddonService
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 100000)]
        public decimal PriceInINR { get; set; }

        public AddonPricingUnit Unit { get; set; } = AddonPricingUnit.PerStay;

        [MaxLength(100)]
        public string IconClass { get; set; } = "bi-stars";

        public bool IsActive { get; set; } = true;

        public List<BookingService> BookingServices { get; set; } = new();

        [NotMapped]
        public string UnitDisplay => Unit switch
        {
            AddonPricingUnit.PerStay => "fixed per stay",
            AddonPricingUnit.PerPerson => "per person",
            AddonPricingUnit.PerHour => "per hour",
            AddonPricingUnit.PerBed => "per unit",
            _ => ""
        };
    }
}
