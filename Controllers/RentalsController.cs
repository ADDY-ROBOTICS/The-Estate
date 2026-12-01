using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;
using TheEstate.ViewModels;

namespace TheEstate.Controllers
{
    public class RentalsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RentalsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Rentals
        public async Task<IActionResult> Index(
            string? category,
            decimal? maxPrice,
            int? minGuests,
            string? sortBy,
            string? search)
        {
            var query = _context.RentalPackages
                .Include(p => p.PackageFacilities)
                    .ThenInclude(pf => pf.Facility)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) || p.ShortDescription.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<RentalCategory>(category, out var catEnum))
            {
                query = query.Where(p => p.Category == catEnum);
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                query = query.Where(p => p.PriceInINR <= maxPrice.Value);
            }

            if (minGuests.HasValue && minGuests.Value > 0)
            {
                query = query.Where(p => p.MaxGuests >= minGuests.Value);
            }

            query = sortBy switch
            {
                "price_asc" => query.OrderBy(p => p.PriceInINR),
                "price_desc" => query.OrderByDescending(p => p.PriceInINR),
                "capacity" => query.OrderByDescending(p => p.MaxGuests),
                _ => query.OrderBy(p => p.DisplayOrder)
            };

            var packages = await query.ToListAsync();
            var facilities = await _context.Facilities.ToListAsync();

            var vm = new ExploreViewModel
            {
                Packages = packages,
                AllFacilities = facilities,
                SelectedCategory = category,
                MaxPrice = maxPrice,
                MinGuests = minGuests,
                SortBy = sortBy,
                SearchQuery = search
            };

            return View(vm);
        }

        // GET: /Rentals/Details/slug
        public async Task<IActionResult> Details(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return NotFound();
            }

            var package = await _context.RentalPackages
                .Include(p => p.PackageFacilities)
                    .ThenInclude(pf => pf.Facility)
                .Include(p => p.Images)
                .Include(p => p.Reviews.Where(r => r.IsApproved))
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

            if (package == null)
            {
                return NotFound();
            }

            var facilities = package.PackageFacilities
                .Where(pf => pf.Facility != null)
                .Select(pf => pf.Facility!)
                .ToList();

            var additionalImages = await _context.PropertyImages
                .Where(i => i.RentalPackageId == package.Id)
                .OrderBy(i => i.DisplayOrder)
                .ToListAsync();

            var availableServices = await _context.AddonServices
                .Where(s => s.IsActive)
                .ToListAsync();

            var relatedPackages = await _context.RentalPackages
                .Where(p => p.Id != package.Id && p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .Take(3)
                .ToListAsync();

            var vm = new RentalDetailViewModel
            {
                Package = package,
                AdditionalImages = additionalImages,
                Facilities = facilities,
                AvailableServices = availableServices,
                Reviews = package.Reviews,
                RelatedPackages = relatedPackages
            };

            return View(vm);
        }
    }
}
