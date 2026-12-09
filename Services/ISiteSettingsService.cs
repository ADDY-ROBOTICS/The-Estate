using Microsoft.EntityFrameworkCore;
using TheEstate.Data;

namespace TheEstate.Services
{
    public class SiteContactInfo
    {
        public string PropertyName { get; set; } = "THE ESTATE - Luxury Farmhouse & Private Villa";
        public string PropertyAddress { get; set; } = "Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan";
        public string ContactEmail { get; set; } = "concierge@theestate.com";
        public string ContactPhone { get; set; } = "+91 96608 46577";
        public string WhatsAppNumber { get; set; } = "919660846577";
    }

    public interface ISiteSettingsService
    {
        Task<SiteContactInfo> GetContactInfoAsync();
        Task<string> GetSettingAsync(string key, string defaultValue = "");
    }

    public class SiteSettingsService : ISiteSettingsService
    {
        private readonly ApplicationDbContext _context;

        public SiteSettingsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SiteContactInfo> GetContactInfoAsync()
        {
            try
            {
                var settings = await _context.SiteSettings
                    .AsNoTracking()
                    .Where(s => s.Category == "Contact" || s.Key == "PropertyName")
                    .ToDictionaryAsync(s => s.Key, s => s.Value);

                var rawWa = settings.GetValueOrDefault("WhatsAppNumber", "919660846577")
                    .Replace("+", "").Replace(" ", "").Replace("-", "");
                if (rawWa.Length == 10)
                {
                    rawWa = "91" + rawWa;
                }

                return new SiteContactInfo
                {
                    PropertyName = settings.GetValueOrDefault("PropertyName", "THE ESTATE - Luxury Farmhouse & Private Villa"),
                    PropertyAddress = settings.GetValueOrDefault("PropertyAddress", "Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan"),
                    ContactEmail = settings.GetValueOrDefault("ContactEmail", "concierge@theestate.com"),
                    ContactPhone = settings.GetValueOrDefault("ContactPhone", "+91 96608 46577"),
                    WhatsAppNumber = rawWa
                };
            }
            catch
            {
                return new SiteContactInfo();
            }
        }

        public async Task<string> GetSettingAsync(string key, string defaultValue = "")
        {
            try
            {
                var setting = await _context.SiteSettings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Key == key);
                return setting?.Value ?? defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }
    }
}
