using TheEstate.Models;

namespace TheEstate.ViewModels
{
    public class HomeViewModel
    {
        public List<RentalPackage> FeaturedPackages { get; set; } = new();
        public List<RentalPackage> AllPackages { get; set; } = new();
        public List<PropertyImage> GalleryImages { get; set; } = new();
        public List<Review> Testimonials { get; set; } = new();
        public List<Facility> Highlights { get; set; } = new();

        // Search bar inputs
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public int Guests { get; set; } = 2;
        public int? PackageId { get; set; }
    }

    public class ExploreViewModel
    {
        public List<RentalPackage> Packages { get; set; } = new();
        public List<Facility> AllFacilities { get; set; } = new();
        public string? SelectedCategory { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? MinGuests { get; set; }
        public List<int> SelectedFacilityIds { get; set; } = new();
        public string? SortBy { get; set; }
        public string? SearchQuery { get; set; }
    }

    public class RentalDetailViewModel
    {
        public RentalPackage Package { get; set; } = new();
        public List<PropertyImage> AdditionalImages { get; set; } = new();
        public List<Facility> Facilities { get; set; } = new();
        public List<AddonService> AvailableServices { get; set; } = new();
        public List<Review> Reviews { get; set; } = new();
        public List<RentalPackage> RelatedPackages { get; set; } = new();
    }
}
