using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;
using TheEstate.ViewModels;

namespace TheEstate.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var featuredPackages = await _context.RentalPackages
                .Where(p => p.IsActive && p.IsFeatured)
                .OrderBy(p => p.DisplayOrder)
                .Take(4)
                .ToListAsync();

            var allPackages = await _context.RentalPackages
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            var galleryImages = await _context.PropertyImages
                .OrderBy(i => i.DisplayOrder)
                .Take(8)
                .ToListAsync();

            var testimonials = await _context.Reviews
                .Where(r => r.IsApproved)
                .OrderByDescending(r => r.Rating)
                .ThenByDescending(r => r.CreatedAt)
                .Take(6)
                .ToListAsync();

            var highlights = await _context.Facilities
                .Take(8)
                .ToListAsync();

            var vm = new HomeViewModel
            {
                FeaturedPackages = featuredPackages,
                AllPackages = allPackages,
                GalleryImages = galleryImages,
                Testimonials = testimonials,
                Highlights = highlights,
                CheckIn = DateTime.UtcNow.AddDays(1).Date,
                CheckOut = DateTime.UtcNow.AddDays(2).Date,
                Guests = 2
            };

            return View(vm);
        }

        public async Task<IActionResult> Pricing()
        {
            var packages = await _context.RentalPackages
                .Include(p => p.PackageFacilities)
                    .ThenInclude(pf => pf.Facility)
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            var facilities = await _context.Facilities.ToListAsync();
            ViewBag.AllFacilities = facilities;

            return View(packages);
        }

        public async Task<IActionResult> Gallery()
        {
            var images = await _context.PropertyImages
                .Include(i => i.RentalPackage)
                .OrderBy(i => i.DisplayOrder)
                .ToListAsync();

            return View(images);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View(new ContactMessage());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactMessage model)
        {
            if (ModelState.IsValid)
            {
                model.CreatedAt = DateTime.UtcNow;
                model.IsRead = false;
                _context.ContactMessages.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Thank you for reaching out to The Estate Concierge. Our reservations team will contact you shortly.";
                return RedirectToAction(nameof(Contact));
            }

            TempData["ErrorMessage"] = "Please fill in all required fields accurately.";
            return View(model);
        }

        public IActionResult Faq()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
