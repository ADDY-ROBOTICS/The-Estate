using Microsoft.EntityFrameworkCore;
using TheEstate.Data;
using TheEstate.Models;

namespace TheEstate.Services
{
    public class AvailabilityCheckResult
    {
        public bool IsAvailable { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ConflictReason { get; set; }
    }

    public interface IAvailabilityService
    {
        Task<AvailabilityCheckResult> CheckAvailabilityAsync(
            int rentalPackageId,
            DateTime checkInDate,
            DateTime checkOutDate,
            string? timeSlot = null,
            int? excludeBookingId = null);

        Task<List<DateTime>> GetBlockedDatesForPackageAsync(int rentalPackageId, int year, int month);
    }

    public class AvailabilityService : IAvailabilityService
    {
        private readonly ApplicationDbContext _context;

        public AvailabilityService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AvailabilityCheckResult> CheckAvailabilityAsync(
            int rentalPackageId,
            DateTime checkInDate,
            DateTime checkOutDate,
            string? timeSlot = null,
            int? excludeBookingId = null)
        {
            var targetPackage = await _context.RentalPackages
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == rentalPackageId);

            if (targetPackage == null)
            {
                return new AvailabilityCheckResult
                {
                    IsAvailable = false,
                    Message = "Rental package does not exist."
                };
            }

            DateTime checkIn = checkInDate.Date;
            DateTime checkOut = checkOutDate.Date;

            if (targetPackage.PricingType == PricingType.Per4Hours)
            {
                checkOut = checkIn; // 4-hour slots are on the same day
            }
            else if (checkOut <= checkIn)
            {
                return new AvailabilityCheckResult
                {
                    IsAvailable = false,
                    Message = "Check-out date must be after check-in date."
                };
            }

            // 1. Check Admin Manual Blocked Dates
            var blockedDatesQuery = _context.BlockedDates
                .Where(b => (b.RentalPackageId == null || b.RentalPackageId == rentalPackageId)
                         && b.StartDate.Date < checkOut
                         && b.EndDate.Date > checkIn);

            var blocked = await blockedDatesQuery.FirstOrDefaultAsync();
            if (blocked != null)
            {
                return new AvailabilityCheckResult
                {
                    IsAvailable = false,
                    Message = "Selected dates are blocked by management.",
                    ConflictReason = blocked.Reason
                };
            }

            // 2. Fetch all conflicting active bookings that overlap with requested range
            var overlappingBookingsQuery = _context.Bookings
                .Include(b => b.RentalPackage)
                .Where(b => b.Status != BookingStatus.Cancelled
                         && b.CheckInDate.Date < checkOut
                         && b.CheckOutDate.Date > checkIn);

            if (excludeBookingId.HasValue)
            {
                overlappingBookingsQuery = overlappingBookingsQuery.Where(b => b.Id != excludeBookingId.Value);
            }

            var overlappingBookings = await overlappingBookingsQuery.ToListAsync();

            // 3. Hierarchical Conflict Rules
            bool isTargetEntireEstate = targetPackage.Category == RentalCategory.EntireProperty;
            bool isTargetMansion = targetPackage.Category == RentalCategory.Mansion || targetPackage.Slug.Contains("mansion");
            bool isTargetPool = targetPackage.Slug.Contains("pool");
            bool isTargetLawn = targetPackage.Slug.Contains("lawn") || targetPackage.Slug.Contains("garden");
            bool isTargetRoom = targetPackage.Category == RentalCategory.Room;

            foreach (var b in overlappingBookings)
            {
                var bookedPkg = b.RentalPackage;
                if (bookedPkg == null) continue;

                // Rule A: Same Package Overlap
                if (b.RentalPackageId == rentalPackageId)
                {
                    // If hourly slot, check if same slot
                    if (targetPackage.PricingType == PricingType.Per4Hours)
                    {
                        if (string.Equals(b.TimeSlot, timeSlot, StringComparison.OrdinalIgnoreCase))
                        {
                            return new AvailabilityCheckResult
                            {
                                IsAvailable = false,
                                Message = $"The {targetPackage.Name} is already booked for {timeSlot} on {checkIn:dd MMM yyyy}.",
                                ConflictReason = $"Slot conflict: Booking #{b.BookingReference}"
                            };
                        }
                    }
                    else
                    {
                        return new AvailabilityCheckResult
                        {
                            IsAvailable = false,
                            Message = $"The {targetPackage.Name} is already reserved for the selected dates ({b.CheckInDate:dd MMM} - {b.CheckOutDate:dd MMM yyyy}).",
                            ConflictReason = $"Overlapping reservation: Booking #{b.BookingReference}"
                        };
                    }
                }

                // Rule B: Entire Farmhouse conflict
                // If requested is Entire Farmhouse, ANY other active booking on these dates blocks it!
                if (isTargetEntireEstate)
                {
                    return new AvailabilityCheckResult
                    {
                        IsAvailable = false,
                        Message = $"The Entire Farmhouse cannot be booked because '{bookedPkg.Name}' is already reserved on overlapping dates.",
                        ConflictReason = $"Facility conflict: {bookedPkg.Name} is occupied (Ref #{b.BookingReference})"
                    };
                }

                // Conversely, if Entire Farmhouse is booked, NO OTHER sub-facility can be booked!
                if (bookedPkg.Category == RentalCategory.EntireProperty)
                {
                    return new AvailabilityCheckResult
                    {
                        IsAvailable = false,
                        Message = $"The entire estate is exclusively reserved for a private party on these dates.",
                        ConflictReason = $"Exclusive buyout in effect (Ref #{b.BookingReference})"
                    };
                }

                // Rule C: Mansion conflicts
                bool bookedIsMansion = bookedPkg.Category == RentalCategory.Mansion || bookedPkg.Slug.Contains("mansion");
                if (isTargetMansion && bookedIsMansion)
                {
                    return new AvailabilityCheckResult
                    {
                        IsAvailable = false,
                        Message = $"The mansion is already occupied under package '{bookedPkg.Name}'.",
                        ConflictReason = $"Mansion overlap with {bookedPkg.Name} (Ref #{b.BookingReference})"
                    };
                }

                // If target is room and booked is mansion
                if (isTargetRoom && bookedIsMansion)
                {
                    return new AvailabilityCheckResult
                    {
                        IsAvailable = false,
                        Message = $"Individual rooms cannot be booked because the entire Mansion is reserved under '{bookedPkg.Name}'.",
                        ConflictReason = $"Mansion buyout conflict (Ref #{b.BookingReference})"
                    };
                }

                // If target is mansion and booked is room
                if (isTargetMansion && bookedPkg.Category == RentalCategory.Room)
                {
                    return new AvailabilityCheckResult
                    {
                        IsAvailable = false,
                        Message = $"The Mansion cannot be booked because individual rooms are already reserved on these dates.",
                        ConflictReason = $"Room conflict: {bookedPkg.Name} (Ref #{b.BookingReference})"
                    };
                }

                // Rule D: Pool conflicts
                bool bookedHasPool = bookedPkg.Slug.Contains("pool");
                if (isTargetPool && bookedHasPool)
                {
                    // If either is all-day or slots collide
                    if (targetPackage.PricingType != PricingType.Per4Hours || bookedPkg.PricingType != PricingType.Per4Hours)
                    {
                        return new AvailabilityCheckResult
                        {
                            IsAvailable = false,
                            Message = $"The swimming pool is reserved for '{bookedPkg.Name}' on these dates.",
                            ConflictReason = $"Pool overlap with {bookedPkg.Name}"
                        };
                    }
                    else if (string.Equals(b.TimeSlot, timeSlot, StringComparison.OrdinalIgnoreCase))
                    {
                        return new AvailabilityCheckResult
                        {
                            IsAvailable = false,
                            Message = $"The swimming pool is booked for {timeSlot} on {checkIn:dd MMM yyyy}.",
                            ConflictReason = $"Pool slot conflict"
                        };
                    }
                }

                // Rule E: Lawn / Garden conflicts
                bool bookedHasLawn = bookedPkg.Slug.Contains("lawn") || bookedPkg.Slug.Contains("garden");
                if (isTargetLawn && bookedHasLawn)
                {
                    if (targetPackage.PricingType != PricingType.Per4Hours || bookedPkg.PricingType != PricingType.Per4Hours)
                    {
                        return new AvailabilityCheckResult
                        {
                            IsAvailable = false,
                            Message = $"The garden/lawn is reserved for '{bookedPkg.Name}' on these dates.",
                            ConflictReason = $"Lawn overlap with {bookedPkg.Name}"
                        };
                    }
                    else if (string.Equals(b.TimeSlot, timeSlot, StringComparison.OrdinalIgnoreCase))
                    {
                        return new AvailabilityCheckResult
                        {
                            IsAvailable = false,
                            Message = $"The garden/lawn is booked for {timeSlot} on {checkIn:dd MMM yyyy}.",
                            ConflictReason = $"Lawn slot conflict"
                        };
                    }
                }
            }

            return new AvailabilityCheckResult
            {
                IsAvailable = true,
                Message = "Package is available for the selected dates!"
            };
        }

        public async Task<List<DateTime>> GetBlockedDatesForPackageAsync(int rentalPackageId, int year, int month)
        {
            var startOfMonth = new DateTime(year, month, 1);
            var endOfMonth = startOfMonth.AddMonths(1);

            var blockedDates = new HashSet<DateTime>();

            // Get admin blocks
            var blocks = await _context.BlockedDates
                .Where(b => (b.RentalPackageId == null || b.RentalPackageId == rentalPackageId)
                         && b.StartDate < endOfMonth && b.EndDate > startOfMonth)
                .ToListAsync();

            foreach (var b in blocks)
            {
                var cur = b.StartDate.Date < startOfMonth ? startOfMonth : b.StartDate.Date;
                var end = b.EndDate.Date > endOfMonth ? endOfMonth : b.EndDate.Date;
                for (var d = cur; d < end; d = d.AddDays(1))
                {
                    blockedDates.Add(d);
                }
            }

            // Get booked dates
            var bookings = await _context.Bookings
                .Where(b => b.Status != BookingStatus.Cancelled
                         && b.CheckInDate < endOfMonth && b.CheckOutDate > startOfMonth)
                .ToListAsync();

            var pkg = await _context.RentalPackages.FindAsync(rentalPackageId);
            bool isEntire = pkg?.Category == RentalCategory.EntireProperty;

            foreach (var b in bookings)
            {
                if (b.RentalPackageId == rentalPackageId || isEntire || b.RentalPackageId == 1) // 1 is usually entire farmhouse
                {
                    var cur = b.CheckInDate.Date < startOfMonth ? startOfMonth : b.CheckInDate.Date;
                    var end = b.CheckOutDate.Date > endOfMonth ? endOfMonth : b.CheckOutDate.Date;
                    for (var d = cur; d < end; d = d.AddDays(1))
                    {
                        blockedDates.Add(d);
                    }
                }
            }

            return blockedDates.OrderBy(d => d).ToList();
        }
    }
}
