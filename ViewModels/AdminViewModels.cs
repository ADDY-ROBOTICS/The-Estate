using TheEstate.Models;

namespace TheEstate.ViewModels
{
    public class AdminDashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalBookings { get; set; }
        public int ActiveBookings { get; set; }
        public int TotalCustomers { get; set; }
        public int UnreadMessages { get; set; }
        public List<Booking> RecentBookings { get; set; } = new();
        public List<RentalPackage> TopPackages { get; set; } = new();
        public Dictionary<string, decimal> MonthlyRevenue { get; set; } = new();
        public Dictionary<string, int> BookingsByPackage { get; set; } = new();
    }
}
