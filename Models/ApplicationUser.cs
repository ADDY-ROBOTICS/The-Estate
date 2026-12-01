using Microsoft.AspNetCore.Identity;

namespace TheEstate.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? City { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public List<Booking> Bookings { get; set; } = new();
    }
}
