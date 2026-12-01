using System.ComponentModel.DataAnnotations;

namespace TheEstate.Models
{
    public class Facility
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string IconClass { get; set; } = "bi-check-circle";

        [MaxLength(250)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Category { get; set; } = "General"; // Outdoor, Wellness, Comfort, Service

        public List<PackageFacility> PackageFacilities { get; set; } = new();
    }

    public class PackageFacility
    {
        public int RentalPackageId { get; set; }
        public RentalPackage? RentalPackage { get; set; }

        public int FacilityId { get; set; }
        public Facility? Facility { get; set; }
    }
}
