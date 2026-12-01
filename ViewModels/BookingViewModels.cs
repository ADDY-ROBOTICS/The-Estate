using System.ComponentModel.DataAnnotations;
using TheEstate.Models;
using TheEstate.Services;

namespace TheEstate.ViewModels
{
    public class BookingCreateViewModel
    {
        public int RentalPackageId { get; set; }
        public RentalPackage? Package { get; set; }

        [Required(ErrorMessage = "Check-in date is required")]
        [DataType(DataType.Date)]
        public DateTime CheckInDate { get; set; } = DateTime.UtcNow.AddDays(1).Date;

        [Required(ErrorMessage = "Check-out date is required")]
        [DataType(DataType.Date)]
        public DateTime CheckOutDate { get; set; } = DateTime.UtcNow.AddDays(2).Date;

        public string? TimeSlot { get; set; }

        [Required, Range(1, 100, ErrorMessage = "At least 1 guest is required")]
        public int NumberOfGuests { get; set; } = 2;

        [Required(ErrorMessage = "Your full name is required"), MaxLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required"), EmailAddress, MaxLength(150)]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required"), Phone, MaxLength(30)]
        public string CustomerPhone { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? SpecialRequests { get; set; }

        // Selected add-on services: ServiceId -> Qty
        public Dictionary<int, int> SelectedServices { get; set; } = new();

        public List<AddonService> AvailableServices { get; set; } = new();

        public PriceCalculationResult? CalculatedPrice { get; set; }
    }

    public class CheckoutViewModel
    {
        public Booking Booking { get; set; } = new();
        public RazorpayOrderResult RazorpayOrder { get; set; } = new();
        public string RazorpayKeyId { get; set; } = string.Empty;
        public string CancellationPolicy { get; set; } = string.Empty;
    }

    public class InvoiceViewModel
    {
        public Booking Booking { get; set; } = new();
        public Payment? Payment { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string PropertyAddress { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
    }
}
