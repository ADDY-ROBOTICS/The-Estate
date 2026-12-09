using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;
using TheEstate.ViewModels;

namespace TheEstate.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private async Task<string?> SaveUploadedImageAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExt.Contains(ext) || file.Length > 10 * 1024 * 1024)
            {
                return null;
            }

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);

            var fileName = $"estate_{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/uploads/{fileName}";
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            var totalRevenue = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Completed)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            var totalBookings = await _context.Bookings.CountAsync();
            var activeBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
            var customers = await _userManager.GetUsersInRoleAsync("Customer");
            var unreadMessages = await _context.ContactMessages.CountAsync(m => !m.IsRead);

            var recentBookings = await _context.Bookings
                .Include(b => b.RentalPackage)
                .OrderByDescending(b => b.CreatedAt)
                .Take(6)
                .ToListAsync();

            var topPackages = await _context.RentalPackages
                .Include(p => p.Bookings)
                .OrderByDescending(p => p.Bookings.Count)
                .Take(4)
                .ToListAsync();

            // Monthly revenue aggregation
            var payments = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Completed)
                .OrderBy(p => p.PaidAt)
                .ToListAsync();

            var monthlyRevenue = new Dictionary<string, decimal>();
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            foreach (var m in months) monthlyRevenue[m] = 0;

            foreach (var pay in payments)
            {
                var monthKey = pay.PaidAt.ToString("MMM");
                if (monthlyRevenue.ContainsKey(monthKey))
                    monthlyRevenue[monthKey] += pay.Amount;
                else
                    monthlyRevenue[monthKey] = pay.Amount;
            }

            // Bookings by package
            var packageBookings = await _context.RentalPackages
                .Select(p => new { p.Name, Count = p.Bookings.Count })
                .ToDictionaryAsync(x => x.Name, x => x.Count);

            var vm = new AdminDashboardViewModel
            {
                TotalRevenue = totalRevenue,
                TotalBookings = totalBookings,
                ActiveBookings = activeBookings,
                TotalCustomers = customers.Count,
                UnreadMessages = unreadMessages,
                RecentBookings = recentBookings,
                TopPackages = topPackages,
                MonthlyRevenue = monthlyRevenue,
                BookingsByPackage = packageBookings
            };

            return View(vm);
        }

        // GET: /Admin/Bookings
        public async Task<IActionResult> Bookings(string? status, string? search)
        {
            var query = _context.Bookings
                .Include(b => b.RentalPackage)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedAt)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, out var st))
            {
                query = query.Where(b => b.Status == st);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(b => b.BookingReference.ToLower().Contains(term)
                                      || b.CustomerName.ToLower().Contains(term)
                                      || b.CustomerEmail.ToLower().Contains(term)
                                      || b.CustomerPhone.Contains(term));
            }

            var bookings = await query.ToListAsync();
            ViewBag.SelectedStatus = status;
            ViewBag.SearchTerm = search;

            return View(bookings);
        }

        // GET: /Admin/BookingDetails/5
        public async Task<IActionResult> BookingDetails(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.RentalPackage)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.AddonService)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // POST: /Admin/UpdateBookingStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBookingStatus(int id, BookingStatus status)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            booking.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking #{booking.BookingReference} status updated to {status}.";
            return RedirectToAction(nameof(BookingDetails), new { id });
        }

        // GET: /Admin/Packages
        public async Task<IActionResult> Packages()
        {
            var packages = await _context.RentalPackages
                .Include(p => p.PackageFacilities)
                    .ThenInclude(pf => pf.Facility)
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            return View(packages);
        }

        // GET: /Admin/AddPackage
        public IActionResult AddPackage()
        {
            return View(new RentalPackage
            {
                MaxGuests = 20,
                BaseGuests = 10,
                ExtraGuestFee = 1000,
                CheckInTime = "14:00",
                CheckOutTime = "11:00",
                IsActive = true
            });
        }

        // POST: /Admin/AddPackage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPackage(RentalPackage package, IFormFile? coverImage)
        {
            var uploadedPath = await SaveUploadedImageAsync(coverImage);
            if (!string.IsNullOrEmpty(uploadedPath))
            {
                package.ImageUrl = uploadedPath;
                ModelState.Remove(nameof(package.ImageUrl));
            }

            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(package.Slug))
                {
                    package.Slug = package.Name.ToLower().Replace(" ", "-").Replace("/", "-");
                }
                _context.RentalPackages.Add(package);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Rental package '{package.Name}' created successfully.";
                return RedirectToAction(nameof(Packages));
            }
            return View(package);
        }

        // GET: /Admin/EditPackage/5
        public async Task<IActionResult> EditPackage(int id)
        {
            var package = await _context.RentalPackages
                .Include(p => p.PackageFacilities)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (package == null) return NotFound();

            return View(package);
        }

        // POST: /Admin/EditPackage/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPackage(int id, RentalPackage model, IFormFile? coverImage)
        {
            if (id != model.Id) return NotFound();

            var uploadedPath = await SaveUploadedImageAsync(coverImage);
            if (!string.IsNullOrEmpty(uploadedPath))
            {
                model.ImageUrl = uploadedPath;
                ModelState.Remove(nameof(model.ImageUrl));
            }

            if (ModelState.IsValid)
            {
                var pkg = await _context.RentalPackages.FindAsync(id);
                if (pkg == null) return NotFound();

                pkg.Name = model.Name;
                pkg.Slug = model.Slug;
                pkg.Tagline = model.Tagline;
                pkg.ShortDescription = model.ShortDescription;
                pkg.FullDescription = model.FullDescription;
                pkg.PriceInINR = model.PriceInINR;
                pkg.PricingType = model.PricingType;
                pkg.Category = model.Category;
                pkg.MaxGuests = model.MaxGuests;
                pkg.BaseGuests = model.BaseGuests;
                pkg.ExtraGuestFee = model.ExtraGuestFee;
                pkg.BedroomCount = model.BedroomCount;
                pkg.BathroomCount = model.BathroomCount;
                pkg.SizeSqFt = model.SizeSqFt;
                pkg.CheckInTime = model.CheckInTime;
                pkg.CheckOutTime = model.CheckOutTime;
                pkg.ImageUrl = model.ImageUrl;
                pkg.IsActive = model.IsActive;
                pkg.IsFeatured = model.IsFeatured;
                pkg.DisplayOrder = model.DisplayOrder;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Package '{pkg.Name}' updated successfully.";
                return RedirectToAction(nameof(Packages));
            }

            return View(model);
        }

        // GET: /Admin/Facilities
        public async Task<IActionResult> Facilities()
        {
            var facilities = await _context.Facilities.ToListAsync();
            return View(facilities);
        }

        // POST: /Admin/AddFacility
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFacility(Facility facility)
        {
            if (ModelState.IsValid)
            {
                _context.Facilities.Add(facility);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Facility '{facility.Name}' added.";
            }
            return RedirectToAction(nameof(Facilities));
        }

        // POST: /Admin/DeleteFacility/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFacility(int id)
        {
            var fac = await _context.Facilities.FindAsync(id);
            if (fac != null)
            {
                _context.Facilities.Remove(fac);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Facility removed.";
            }
            return RedirectToAction(nameof(Facilities));
        }

        // GET: /Admin/Services
        public async Task<IActionResult> Services()
        {
            var services = await _context.AddonServices.ToListAsync();
            return View(services);
        }

        // POST: /Admin/AddService
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddService(AddonService service)
        {
            if (ModelState.IsValid)
            {
                _context.AddonServices.Add(service);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Add-on service '{service.Name}' added.";
            }
            return RedirectToAction(nameof(Services));
        }

        // POST: /Admin/ToggleService
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleService(int id)
        {
            var svc = await _context.AddonServices.FindAsync(id);
            if (svc != null)
            {
                svc.IsActive = !svc.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Service '{svc.Name}' is now {(svc.IsActive ? "Active" : "Disabled")}.";
            }
            return RedirectToAction(nameof(Services));
        }

        // GET: /Admin/BlockedDates
        public async Task<IActionResult> BlockedDates()
        {
            var blocked = await _context.BlockedDates
                .Include(b => b.RentalPackage)
                .OrderByDescending(b => b.StartDate)
                .ToListAsync();

            ViewBag.Packages = await _context.RentalPackages.Where(p => p.IsActive).ToListAsync();
            return View(blocked);
        }

        // POST: /Admin/AddBlockedDate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBlockedDate(BlockedDate model)
        {
            if (model.EndDate <= model.StartDate)
            {
                TempData["ErrorMessage"] = "End date must be after start date.";
                return RedirectToAction(nameof(BlockedDates));
            }

            model.CreatedAt = DateTime.UtcNow;
            _context.BlockedDates.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Availability block date range added.";
            return RedirectToAction(nameof(BlockedDates));
        }

        // POST: /Admin/DeleteBlockedDate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBlockedDate(int id)
        {
            var item = await _context.BlockedDates.FindAsync(id);
            if (item != null)
            {
                _context.BlockedDates.Remove(item);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Availability block removed.";
            }
            return RedirectToAction(nameof(BlockedDates));
        }

        // GET: /Admin/Messages
        public async Task<IActionResult> Messages()
        {
            var messages = await _context.ContactMessages
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();
            return View(messages);
        }

        // POST: /Admin/MarkMessageRead/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkMessageRead(int id)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg != null)
            {
                msg.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Messages));
        }

        // GET: /Admin/Settings
        public async Task<IActionResult> Settings()
        {
            var settings = await _context.SiteSettings.ToListAsync();
            return View(settings);
        }

        // POST: /Admin/UpdateSettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(Dictionary<string, string> settings)
        {
            foreach (var kvp in settings)
            {
                var setting = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == kvp.Key);
                if (setting != null)
                {
                    setting.Value = kvp.Value;
                }
            }
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Platform settings and tax configurations saved.";
            return RedirectToAction(nameof(Settings));
        }

        // GET: /Admin/Images
        public async Task<IActionResult> Images()
        {
            var images = await _context.PropertyImages
                .Include(i => i.RentalPackage)
                .OrderBy(i => i.DisplayOrder)
                .ThenByDescending(i => i.Id)
                .ToListAsync();

            ViewBag.Packages = await _context.RentalPackages.OrderBy(p => p.DisplayOrder).ToListAsync();
            return View(images);
        }

        // POST: /Admin/UploadImage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadImage(string title, string category, int? rentalPackageId, string? imageUrl, IFormFile? imageFile)
        {
            string? finalUrl = await SaveUploadedImageAsync(imageFile);
            if (string.IsNullOrEmpty(finalUrl))
            {
                finalUrl = imageUrl?.Trim();
            }

            if (string.IsNullOrWhiteSpace(finalUrl))
            {
                TempData["ErrorMessage"] = "Please select a valid JPG/PNG/WEBP image file (max 10 MB) or provide an image URL.";
                return RedirectToAction(nameof(Images));
            }

            var maxOrder = await _context.PropertyImages.MaxAsync(i => (int?)i.DisplayOrder) ?? 0;

            _context.PropertyImages.Add(new PropertyImage
            {
                Title = string.IsNullOrWhiteSpace(title) ? "The Estate View" : title.Trim(),
                Category = string.IsNullOrWhiteSpace(category) ? "Mansion" : category,
                RentalPackageId = rentalPackageId,
                ImageUrl = finalUrl,
                DisplayOrder = maxOrder + 1
            });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Farmhouse photo added to the gallery.";
            return RedirectToAction(nameof(Images));
        }

        // POST: /Admin/DeleteImage/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int id)
        {
            var img = await _context.PropertyImages.FindAsync(id);
            if (img != null)
            {
                if (img.ImageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                {
                    var localPath = Path.Combine(_env.WebRootPath, img.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(localPath))
                    {
                        System.IO.File.Delete(localPath);
                    }
                }
                _context.PropertyImages.Remove(img);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Photo removed from gallery.";
            }
            return RedirectToAction(nameof(Images));
        }

        // GET: /Admin/Customers
        public async Task<IActionResult> Customers()
        {
            var users = await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var userRoles = new Dictionary<string, string>();
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                userRoles[u.Id] = roles.Count > 0 ? string.Join(", ", roles) : "Customer";
            }
            ViewBag.UserRoles = userRoles;

            return View(users);
        }
    }
}
