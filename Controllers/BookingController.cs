using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;
using TheEstate.Services;
using TheEstate.ViewModels;

namespace TheEstate.Controllers
{
    public class PriceCalculationRequest
    {
        public int RentalPackageId { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public int NumberOfGuests { get; set; }
        public Dictionary<int, int>? SelectedServices { get; set; }
    }

    public class AvailabilityRequest
    {
        public int RentalPackageId { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public string? TimeSlot { get; set; }
    }

    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPricingService _pricingService;
        private readonly IAvailabilityService _availabilityService;
        private readonly IPaymentService _paymentService;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingController(
            ApplicationDbContext context,
            IPricingService pricingService,
            IAvailabilityService availabilityService,
            IPaymentService paymentService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _pricingService = pricingService;
            _availabilityService = availabilityService;
            _paymentService = paymentService;
            _userManager = userManager;
        }

        // GET: /Booking/Create?packageId=1&checkIn=...&checkOut=...&guests=2
        public async Task<IActionResult> Create(int packageId, DateTime? checkIn, DateTime? checkOut, int? guests)
        {
            var package = await _context.RentalPackages
                .Include(p => p.PackageFacilities)
                    .ThenInclude(pf => pf.Facility)
                .FirstOrDefaultAsync(p => p.Id == packageId && p.IsActive);

            if (package == null)
            {
                TempData["ErrorMessage"] = "The selected rental package could not be found.";
                return RedirectToAction("Index", "Rentals");
            }

            DateTime checkInDate = checkIn?.Date ?? DateTime.UtcNow.AddDays(1).Date;
            DateTime checkOutDate = checkOut?.Date ?? DateTime.UtcNow.AddDays(2).Date;

            if (package.PricingType == PricingType.Per4Hours)
            {
                checkOutDate = checkInDate;
            }
            else if (checkOutDate <= checkInDate)
            {
                checkOutDate = checkInDate.AddDays(1);
            }

            int guestCount = guests ?? package.BaseGuests;
            if (guestCount > package.MaxGuests) guestCount = package.MaxGuests;
            if (guestCount < 1) guestCount = 1;

            var availableServices = await _context.AddonServices
                .Where(s => s.IsActive)
                .ToListAsync();

            // Autofill user details if logged in
            string customerName = "";
            string customerEmail = "";
            string customerPhone = "";

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    customerName = user.FullName;
                    customerEmail = user.Email ?? "";
                    customerPhone = user.PhoneNumber ?? "";
                }
            }

            var calculatedPrice = await _pricingService.CalculatePriceAsync(
                package.Id, checkInDate, checkOutDate, guestCount, null);

            var vm = new BookingCreateViewModel
            {
                RentalPackageId = package.Id,
                Package = package,
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                NumberOfGuests = guestCount,
                CustomerName = customerName,
                CustomerEmail = customerEmail,
                CustomerPhone = customerPhone,
                AvailableServices = availableServices,
                CalculatedPrice = calculatedPrice
            };

            return View(vm);
        }

        // POST: /Booking/CalculatePrice (AJAX)
        [HttpPost]
        public async Task<IActionResult> CalculatePrice([FromBody] PriceCalculationRequest request)
        {
            if (request == null || request.RentalPackageId <= 0)
            {
                return Json(new { success = false, message = "Invalid calculation parameters." });
            }

            try
            {
                var result = await _pricingService.CalculatePriceAsync(
                    request.RentalPackageId,
                    request.CheckInDate,
                    request.CheckOutDate,
                    request.NumberOfGuests,
                    request.SelectedServices);

                return Json(new { success = true, result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: /Booking/CheckAvailability (AJAX)
        [HttpPost]
        public async Task<IActionResult> CheckAvailability([FromBody] AvailabilityRequest request)
        {
            if (request == null || request.RentalPackageId <= 0)
            {
                return Json(new { success = false, message = "Invalid availability request." });
            }

            var result = await _availabilityService.CheckAvailabilityAsync(
                request.RentalPackageId,
                request.CheckInDate,
                request.CheckOutDate,
                request.TimeSlot);

            return Json(new { success = true, result });
        }

        // POST: /Booking/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingCreateViewModel model)
        {
            var package = await _context.RentalPackages.FirstOrDefaultAsync(p => p.Id == model.RentalPackageId);
            if (package == null)
            {
                TempData["ErrorMessage"] = "Rental package not found.";
                return RedirectToAction("Index", "Rentals");
            }

            // Server-side availability and overlap conflict check
            var availability = await _availabilityService.CheckAvailabilityAsync(
                package.Id,
                model.CheckInDate,
                model.CheckOutDate,
                model.TimeSlot);

            if (!availability.IsAvailable)
            {
                ModelState.AddModelError("", availability.Message);
                TempData["ErrorMessage"] = availability.Message;

                model.Package = package;
                model.AvailableServices = await _context.AddonServices.Where(s => s.IsActive).ToListAsync();
                model.CalculatedPrice = await _pricingService.CalculatePriceAsync(
                    package.Id, model.CheckInDate, model.CheckOutDate, model.NumberOfGuests, model.SelectedServices);
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                model.Package = package;
                model.AvailableServices = await _context.AddonServices.Where(s => s.IsActive).ToListAsync();
                model.CalculatedPrice = await _pricingService.CalculatePriceAsync(
                    package.Id, model.CheckInDate, model.CheckOutDate, model.NumberOfGuests, model.SelectedServices);
                return View(model);
            }

            // RECALCULATE PRICES SECURELY ON SERVER
            var pricing = await _pricingService.CalculatePriceAsync(
                package.Id,
                model.CheckInDate,
                model.CheckOutDate,
                model.NumberOfGuests,
                model.SelectedServices);

            // Generate Unique Booking Reference: e.g. EST-2026-AB12C
            string reference = "EST-" + DateTime.UtcNow.Year + "-" + Guid.NewGuid().ToString("N")[..5].ToUpper();

            string? userId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                userId = user?.Id;
            }

            var booking = new Booking
            {
                BookingReference = reference,
                UserId = userId,
                RentalPackageId = package.Id,
                CustomerName = model.CustomerName,
                CustomerEmail = model.CustomerEmail,
                CustomerPhone = model.CustomerPhone,
                CheckInDate = model.CheckInDate.Date,
                CheckOutDate = model.CheckOutDate.Date,
                TimeSlot = model.TimeSlot,
                NumberOfGuests = model.NumberOfGuests,
                DurationDaysOrNights = pricing.DurationUnits,
                BaseAmount = pricing.BaseTotal,
                ExtraGuestsAmount = pricing.ExtraGuestsTotal,
                ServicesAmount = pricing.ServicesTotal,
                TaxRate = pricing.TaxRatePercentage,
                TaxAmount = pricing.TaxAmount,
                TotalAmount = pricing.GrandTotal,
                Status = BookingStatus.Pending,
                SpecialRequests = model.SpecialRequests,
                CreatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Save selected services
            foreach (var s in pricing.SelectedServices)
            {
                _context.BookingServices.Add(new BookingService
                {
                    BookingId = booking.Id,
                    AddonServiceId = s.ServiceId,
                    Quantity = s.Quantity,
                    UnitPrice = s.UnitPrice,
                    TotalPrice = s.TotalPrice
                });
            }
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Checkout), new { bookingId = booking.Id });
        }

        // GET: /Booking/Checkout?bookingId=5
        public async Task<IActionResult> Checkout(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.RentalPackage)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.AddonService)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking record not found.";
                return RedirectToAction("Index", "Rentals");
            }

            if (booking.Status == BookingStatus.Confirmed)
            {
                return RedirectToAction(nameof(Confirmation), new { bookingId = booking.Id });
            }

            var orderResult = await _paymentService.CreateOrderAsync(booking);

            var policySetting = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "CancellationPolicy");
            string policy = policySetting?.Value ?? "Free cancellation up to 48 hours before check-in.";

            var vm = new CheckoutViewModel
            {
                Booking = booking,
                RazorpayOrder = orderResult,
                RazorpayKeyId = orderResult.KeyId,
                CancellationPolicy = policy
            };

            return View(vm);
        }

        // POST: /Booking/VerifyRazorpayPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyRazorpayPayment(int bookingId, string razorpayOrderId, string razorpayPaymentId, string razorpaySignature)
        {
            var result = await _paymentService.VerifyRazorpayPaymentAsync(bookingId, razorpayOrderId, razorpayPaymentId, razorpaySignature);

            if (result.Success)
            {
                TempData["SuccessMessage"] = "Payment verified successfully! Your luxury reservation is confirmed.";
                return RedirectToAction(nameof(Confirmation), new { bookingId });
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "Payment verification failed. Please try again.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        // POST: /Booking/ProcessSimulatedPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessSimulatedPayment(int bookingId, string method)
        {
            var result = await _paymentService.ProcessSimulatedPaymentAsync(bookingId, method);

            if (result.Success)
            {
                TempData["SuccessMessage"] = "Payment processed successfully in verified test mode! Your luxury reservation is confirmed.";
                return RedirectToAction(nameof(Confirmation), new { bookingId });
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "Payment processing failed.";
            return RedirectToAction(nameof(Checkout), new { bookingId });
        }

        // GET: /Booking/Confirmation?bookingId=5
        public async Task<IActionResult> Confirmation(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.RentalPackage)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.AddonService)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // GET: /Booking/Invoice?bookingId=5
        public async Task<IActionResult> Invoice(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.RentalPackage)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.AddonService)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            var propName = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "PropertyName");
            var propAddr = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "PropertyAddress");
            var email = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "ContactEmail");
            var phone = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "ContactPhone");

            var vm = new InvoiceViewModel
            {
                Booking = booking,
                Payment = booking.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Completed),
                PropertyName = propName?.Value ?? "THE ESTATE",
                PropertyAddress = propAddr?.Value ?? "Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan",
                ContactEmail = email?.Value ?? "concierge@theestate.com",
                ContactPhone = phone?.Value ?? "+91 96608 46577"
            };

            return View(vm);
        }
    }
}
