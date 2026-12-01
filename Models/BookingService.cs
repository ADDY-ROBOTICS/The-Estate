using System.ComponentModel.DataAnnotations.Schema;

namespace TheEstate.Models
{
    public class BookingService
    {
        public int Id { get; set; }

        public int BookingId { get; set; }
        public Booking? Booking { get; set; }

        public int AddonServiceId { get; set; }
        public AddonService? AddonService { get; set; }

        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }
    }
}
