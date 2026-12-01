using System.ComponentModel.DataAnnotations;

namespace TheEstate.Models
{
    public class SiteSetting
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Key { get; set; } = string.Empty;

        [Required]
        public string Value { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Category { get; set; } = "General"; // Taxes, Contact, Policy, Pricing
    }
}
