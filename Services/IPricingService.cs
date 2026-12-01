using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;

namespace TheEstate.Services
{
    public class PriceCalculationResult
    {
        public decimal BasePricePerUnit { get; set; }
        public int DurationUnits { get; set; } // days, nights, or 1 slot
        public decimal BaseTotal { get; set; }
        public int BaseGuestsIncluded { get; set; }
        public int ExtraGuestsCount { get; set; }
        public decimal ExtraGuestRate { get; set; }
        public decimal ExtraGuestsTotal { get; set; }
        public List<ServiceItemSummary> SelectedServices { get; set; } = new();
        public decimal ServicesTotal { get; set; }
        public decimal SubtotalBeforeTax { get; set; }
        public decimal TaxRatePercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal GrandTotal { get; set; }
        public string Currency { get; set; } = "INR";
    }

    public class ServiceItemSummary
    {
        public int ServiceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public interface IPricingService
    {
        Task<PriceCalculationResult> CalculatePriceAsync(
            int rentalPackageId,
            DateTime checkInDate,
            DateTime checkOutDate,
            int numberOfGuests,
            Dictionary<int, int>? selectedServicesWithQty);
    }

    public class PricingService : IPricingService
    {
        private readonly ApplicationDbContext _context;

        public PricingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PriceCalculationResult> CalculatePriceAsync(
            int rentalPackageId,
            DateTime checkInDate,
            DateTime checkOutDate,
            int numberOfGuests,
            Dictionary<int, int>? selectedServicesWithQty)
        {
            var package = await _context.RentalPackages
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == rentalPackageId);

            if (package == null)
            {
                throw new ArgumentException("Rental package not found");
            }

            // Retrieve Tax Rate from SiteSettings (default 18%)
            var taxSetting = await _context.SiteSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Key == "TaxRate");
            decimal taxRate = 18.0m;
            if (taxSetting != null && decimal.TryParse(taxSetting.Value, out var parsedTax))
            {
                taxRate = parsedTax;
            }

            int durationUnits = 1;
            if (package.PricingType == PricingType.PerNight || package.PricingType == PricingType.PerDay)
            {
                var span = (checkOutDate.Date - checkInDate.Date).Days;
                durationUnits = Math.Max(1, span);
            }

            decimal baseTotal = package.PriceInINR * durationUnits;

            // Extra guests
            int extraGuests = Math.Max(0, numberOfGuests - package.BaseGuests);
            decimal extraGuestsTotal = extraGuests * package.ExtraGuestFee * durationUnits;

            // Addon services
            var servicesList = new List<ServiceItemSummary>();
            decimal servicesTotal = 0;

            if (selectedServicesWithQty != null && selectedServicesWithQty.Count > 0)
            {
                var serviceIds = selectedServicesWithQty.Keys.ToList();
                var dbServices = await _context.AddonServices
                    .Where(s => serviceIds.Contains(s.Id) && s.IsActive)
                    .AsNoTracking()
                    .ToListAsync();

                foreach (var s in dbServices)
                {
                    int qty = selectedServicesWithQty[s.Id];
                    if (qty <= 0) continue;

                    decimal lineTotal = 0;
                    if (s.Unit == AddonPricingUnit.PerPerson)
                    {
                        lineTotal = s.PriceInINR * numberOfGuests;
                    }
                    else
                    {
                        lineTotal = s.PriceInINR * qty;
                    }

                    servicesTotal += lineTotal;
                    servicesList.Add(new ServiceItemSummary
                    {
                        ServiceId = s.Id,
                        Name = s.Name,
                        Quantity = qty,
                        UnitPrice = s.PriceInINR,
                        TotalPrice = lineTotal
                    });
                }
            }

            decimal subtotal = baseTotal + extraGuestsTotal + servicesTotal;
            decimal taxAmount = Math.Round(subtotal * (taxRate / 100m), 2);
            decimal grandTotal = subtotal + taxAmount;

            return new PriceCalculationResult
            {
                BasePricePerUnit = package.PriceInINR,
                DurationUnits = durationUnits,
                BaseTotal = baseTotal,
                BaseGuestsIncluded = package.BaseGuests,
                ExtraGuestsCount = extraGuests,
                ExtraGuestRate = package.ExtraGuestFee,
                ExtraGuestsTotal = extraGuestsTotal,
                SelectedServices = servicesList,
                ServicesTotal = servicesTotal,
                SubtotalBeforeTax = subtotal,
                TaxRatePercentage = taxRate,
                TaxAmount = taxAmount,
                GrandTotal = grandTotal,
                Currency = "INR"
            };
        }
    }
}
