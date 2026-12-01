using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TheEstate.Models;

namespace TheEstate.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Ensure database is created
            await context.Database.EnsureCreatedAsync();

            // 1. Seed Roles
            string[] roles = { "Admin", "Customer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Seed Users
            var adminEmail = "admin@theestate.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Estate Administrator",
                    PhoneNumber = "+91 96608 46577",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            var customerEmail = "customer@theestate.com";
            var customerUser = await userManager.FindByEmailAsync(customerEmail);
            if (customerUser == null)
            {
                customerUser = new ApplicationUser
                {
                    UserName = customerEmail,
                    Email = customerEmail,
                    FullName = "Aarav Sharma",
                    PhoneNumber = "+91 98111 22334",
                    Address = "DLF Phase 5, Golf Course Road",
                    City = "Gurugram",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await userManager.CreateAsync(customerUser, "Customer@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(customerUser, "Customer");
                }
            }

            // 3. Seed Site Settings
            if (!await context.SiteSettings.AnyAsync())
            {
                context.SiteSettings.AddRange(
                    new SiteSetting { Key = "TaxRate", Value = "18.0", Description = "GST Tax Percentage (e.g., 18% GST)", Category = "Taxes" },
                    new SiteSetting { Key = "PropertyName", Value = "THE ESTATE - Luxury Farmhouse & Private Villa", Description = "Official property title", Category = "General" },
                    new SiteSetting { Key = "PropertyAddress", Value = "Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan", Description = "Physical address", Category = "Contact" },
                    new SiteSetting { Key = "ContactEmail", Value = "concierge@theestate.com", Description = "Primary inquiry email", Category = "Contact" },
                    new SiteSetting { Key = "ContactPhone", Value = "+91 96608 46577", Description = "Direct telephone hotline", Category = "Contact" },
                    new SiteSetting { Key = "WhatsAppNumber", Value = "919660846577", Description = "WhatsApp reservation channel", Category = "Contact" },
                    new SiteSetting { Key = "RazorpayKeyId", Value = "rzp_test_EstateDemoKey", Description = "Razorpay Key ID (Test/Live)", Category = "Payment" },
                    new SiteSetting { Key = "RazorpayKeySecret", Value = "EstateDemoSecretKey", Description = "Razorpay Key Secret", Category = "Payment" },
                    new SiteSetting { Key = "CancellationPolicy", Value = "Free cancellation up to 48 hours before check-in. 50% refund within 48 to 24 hours. Non-refundable within 24 hours of arrival.", Description = "Guest cancellation rules", Category = "Policy" }
                );
                await context.SaveChangesAsync();
            }
            else
            {
                // Migrate legacy Delhi NCR sample contact values to Bhilwara property details if unchanged
                var existingSettings = await context.SiteSettings.ToListAsync();
                bool changed = false;
                foreach (var s in existingSettings)
                {
                    if (s.Key == "PropertyAddress" && s.Value.Contains("Green Hills Sanctuary"))
                    {
                        s.Value = "Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan";
                        changed = true;
                    }
                    else if (s.Key == "ContactPhone" && s.Value == "+91 98765 43210")
                    {
                        s.Value = "+91 96608 46577";
                        changed = true;
                    }
                    else if (s.Key == "WhatsAppNumber" && (s.Value == "+919876543210" || s.Value == "919876543210"))
                    {
                        s.Value = "919660846577";
                        changed = true;
                    }
                }
                if (changed)
                {
                    await context.SaveChangesAsync();
                }
            }

            // 4. Seed Facilities
            if (!await context.Facilities.AnyAsync())
            {
                context.Facilities.AddRange(
                    new Facility { Name = "Infinity Swimming Pool", IconClass = "bi-water", Category = "Wellness", Description = "Temperature-regulated swimming pool with sunken sun lounger deck." },
                    new Facility { Name = "5-Acre Manicured Lawns", IconClass = "bi-tree", Category = "Outdoor", Description = "Expansive lush bermuda grass lawns ideal for banquets, sports, and strolling." },
                    new Facility { Name = "Heritage Grand Mansion", IconClass = "bi-bank", Category = "Indoor", Description = "Exquisite British-colonial architecture with double-height vaulted ceilings." },
                    new Facility { Name = "Sunken Bonfire Pit", IconClass = "bi-fire", Category = "Outdoor", Description = "Circular stone fire pit with plush outdoor sectional seating." },
                    new Facility { Name = "Live BBQ & Tandoor Station", IconClass = "bi-egg-fried", Category = "Dining", Description = "Professional stainless steel charcoal grill & outdoor clay tandoor." },
                    new Facility { Name = "Gourmet Chef Kitchen", IconClass = "bi-cup-hot", Category = "Dining", Description = "Fully equipped commercial kitchen with walk-in pantry." },
                    new Facility { Name = "Jacuzzi & Spa Baths", IconClass = "bi-droplet", Category = "Wellness", Description = "Italian marble bathrooms with heated hydrotherapy jacuzzi tubs." },
                    new Facility { Name = "Games Pavilion & Billiards", IconClass = "bi-controller", Category = "Indoor", Description = "Full-sized slate pool table, table tennis, foosball, and board game lounge." },
                    new Facility { Name = "500 Mbps Fiber Wi-Fi", IconClass = "bi-wifi", Category = "Comfort", Description = "Enterprise mesh Wi-Fi covering all indoor and outdoor areas." },
                    new Facility { Name = "24/7 Butler & Concierge", IconClass = "bi-person-badge", Category = "Service", Description = "Dedicated staff for luggage, table service, and daily housekeeping." },
                    new Facility { Name = "100% Silent Power Backup", IconClass = "bi-lightning-charge", Category = "Comfort", Description = "Dual automated generators ensuring uninterrupted comfort." },
                    new Facility { Name = "Secure Gated Valet Parking", IconClass = "bi-shield-check", Category = "Security", Description = "Private perimeter security with CCTV and parking for 25+ vehicles." }
                );
                await context.SaveChangesAsync();
            }

            // 5. Seed Addon Services
            if (!await context.AddonServices.AnyAsync())
            {
                context.AddonServices.AddRange(
                    new AddonService
                    {
                        Name = "Live BBQ Grill & Chef Setup",
                        Description = "Private outdoor grill master preparing skewered kebabs, grilled veggies, and marinades.",
                        PriceInINR = 3500,
                        Unit = AddonPricingUnit.PerStay,
                        IconClass = "bi-fire",
                        IsActive = true
                    },
                    new AddonService
                    {
                        Name = "Private Chef & Gourmet Catering",
                        Description = "Dedicated chef crafting 4-course royal farm-to-table lunch & dinner menus.",
                        PriceInINR = 2500,
                        Unit = AddonPricingUnit.PerPerson,
                        IconClass = "bi-cup-hot",
                        IsActive = true
                    },
                    new AddonService
                    {
                        Name = "Luxury Event Fairy Light & Floral Decor",
                        Description = "Canopy fairy lighting, fragrant marigold & rose installations for special celebrations.",
                        PriceInINR = 6000,
                        Unit = AddonPricingUnit.PerStay,
                        IconClass = "bi-stars",
                        IsActive = true
                    },
                    new AddonService
                    {
                        Name = "Evening Bonfire & Acoustic Setup",
                        Description = "Firewood logs, seating arrangement, marshmallows, and ambient Bluetooth acoustic sound.",
                        PriceInINR = 2500,
                        Unit = AddonPricingUnit.PerStay,
                        IconClass = "bi-brightness-high",
                        IsActive = true
                    },
                    new AddonService
                    {
                        Name = "Extra Luxury Bedding & Down Linens",
                        Description = "Rollaway orthopedic luxury bed with 500 thread-count Egyptian cotton linens.",
                        PriceInINR = 1000,
                        Unit = AddonPricingUnit.PerBed,
                        IconClass = "bi-moon-stars",
                        IsActive = true
                    },
                    new AddonService
                    {
                        Name = "Additional Early/Late Flex Hours",
                        Description = "Extend your check-in or checkout by 1 hour with full access to common estate areas.",
                        PriceInINR = 1500,
                        Unit = AddonPricingUnit.PerHour,
                        IconClass = "bi-clock-history",
                        IsActive = true
                    }
                );
                await context.SaveChangesAsync();
            }

            // 6. Seed Rental Packages
            if (!await context.RentalPackages.AnyAsync())
            {
                var facilities = await context.Facilities.ToListAsync();

                var packages = new List<RentalPackage>
                {
                    new RentalPackage
                    {
                        Name = "Entire Farmhouse",
                        Slug = "entire-farmhouse",
                        Tagline = "The Complete Private Haven for Grand Celebrations & Royal Escapes",
                        ShortDescription = "Exclusive uninterrupted buyout of the entire 5-acre estate, including the grand mansion, infinity pool, manicured lawns, all suites, and 24/7 staff.",
                        FullDescription = "Indulge in unmatched privacy and luxury at THE ESTATE. When you reserve the Entire Farmhouse, all 5 acres become exclusively yours. Enjoy full access to the 5-bedroom heritage mansion, the crystalline infinity pool, 5 acres of velvet lawns, outdoor bonfire zones, and professional kitchen. Perfect for destination family reunions, intimate milestone weddings, luxury corporate retreats, and royal weekend staycations.",
                        PriceInINR = 25000,
                        PricingType = PricingType.PerDay,
                        Category = RentalCategory.EntireProperty,
                        MaxGuests = 40,
                        BaseGuests = 16,
                        ExtraGuestFee = 1200,
                        BedroomCount = 6,
                        BathroomCount = 8,
                        SizeSqFt = 22000,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 1
                    },
                    new RentalPackage
                    {
                        Name = "Mansion Only",
                        Slug = "mansion-only",
                        Tagline = "British-Colonial Heritage Living with Palatial Grandeur",
                        ShortDescription = "Full access to the 5-bedroom heritage manor with formal living rooms, dining hall, indoor games lounge, and courtyard.",
                        FullDescription = "The Mansion at THE ESTATE blends classic British-colonial architecture with state-of-the-art modern comforts. Featuring 5 luxury en-suite bedrooms, high wood-beamed ceilings, an ornate dining hall seating 20, a private media and billiards room, and seamless indoor-outdoor verandahs.",
                        PriceInINR = 15000,
                        PricingType = PricingType.PerDay,
                        Category = RentalCategory.Mansion,
                        MaxGuests = 25,
                        BaseGuests = 12,
                        ExtraGuestFee = 1000,
                        BedroomCount = 5,
                        BathroomCount = 6,
                        SizeSqFt = 9500,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 2
                    },
                    new RentalPackage
                    {
                        Name = "Swimming Pool Only",
                        Slug = "swimming-pool-only",
                        Tagline = "A Refreshing 4-Hour Oasis Retreat & Poolside Party",
                        ShortDescription = "Private 4-hour rental of the heated infinity swimming pool, poolside cabana, sun deck, changing rooms, and outdoor shower.",
                        FullDescription = "Escape the city bustle for a pristine 4-hour pool session. Perfect for sunny birthday bashes, pre-wedding cocktail shoots, or family splash days. Includes poolside bluetooth music system, submerged sun loungers, luxury changing suites, and towel service.",
                        PriceInINR = 5000,
                        PricingType = PricingType.Per4Hours,
                        Category = RentalCategory.OutdoorFacility,
                        MaxGuests = 25,
                        BaseGuests = 10,
                        ExtraGuestFee = 500,
                        BedroomCount = 0,
                        BathroomCount = 2,
                        SizeSqFt = 4500,
                        CheckInTime = "Slot-based",
                        CheckOutTime = "4 Hours Duration",
                        ImageUrl = "https://images.unsplash.com/photo-1576013551627-0cc20b96c2a7?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 3
                    },
                    new RentalPackage
                    {
                        Name = "Pool + Mansion",
                        Slug = "pool-and-mansion",
                        Tagline = "The Quintessential Day & Night Luxury Sanctuary",
                        ShortDescription = "Combine the full luxury heritage mansion with exclusive all-day infinity pool access for an idyllic weekend escape.",
                        FullDescription = "The ultimate balance of palatial indoor elegance and refreshing poolside bliss. Enjoy the air-conditioned opulence of the mansion suites alongside unlimited day-and-night swimming, sunset poolside mocktails, and al fresco dining on the stone patio.",
                        PriceInINR = 20000,
                        PricingType = PricingType.PerDay,
                        Category = RentalCategory.Mansion,
                        MaxGuests = 30,
                        BaseGuests = 14,
                        ExtraGuestFee = 1000,
                        BedroomCount = 5,
                        BathroomCount = 7,
                        SizeSqFt = 14000,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 4
                    },
                    new RentalPackage
                    {
                        Name = "Garden/Lawn Only",
                        Slug = "garden-lawn-only",
                        Tagline = "5 Acres of Emerald Splendor for Elegant Gatherings",
                        ShortDescription = "4-hour access to the sprawling manicured lawns, gazebos, walking pathways, and outdoor restrooms for events and shoots.",
                        FullDescription = "Our manicured Bermuda grass lawns offer a serene setting for morning yoga retreats, high teas, fashion photography, brand launches, and intimate social gatherings. Enhanced with mood ambient lighting, landscaped fountains, and dedicated valet parking access.",
                        PriceInINR = 7000,
                        PricingType = PricingType.Per4Hours,
                        Category = RentalCategory.OutdoorFacility,
                        MaxGuests = 100,
                        BaseGuests = 30,
                        ExtraGuestFee = 250,
                        BedroomCount = 0,
                        BathroomCount = 4,
                        SizeSqFt = 35000,
                        CheckInTime = "Slot-based",
                        CheckOutTime = "4 Hours Duration",
                        ImageUrl = "https://images.unsplash.com/photo-1564013799919-ab600027ffc6?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = false,
                        DisplayOrder = 5
                    },
                    new RentalPackage
                    {
                        Name = "Garden + Mansion",
                        Slug = "garden-and-mansion",
                        Tagline = "Stately Elegance Meets Sprawling Verdant Lawns",
                        ShortDescription = "The full heritage mansion paired with all 5 acres of landscaped lawns, ideal for engagement parties and corporate offsites.",
                        FullDescription = "Host unforgettable soirees with indoor dining, plush bridal suites, air-conditioned parlor lounges, and seamless transitions into vast outdoor lawns. Perfect for banquets and celebrations seeking both indoor luxury and expansive outdoor beauty.",
                        PriceInINR = 19000,
                        PricingType = PricingType.PerDay,
                        Category = RentalCategory.Mansion,
                        MaxGuests = 50,
                        BaseGuests = 20,
                        ExtraGuestFee = 800,
                        BedroomCount = 5,
                        BathroomCount = 7,
                        SizeSqFt = 44000,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = false,
                        DisplayOrder = 6
                    },
                    new RentalPackage
                    {
                        Name = "Standard Room",
                        Slug = "standard-room",
                        Tagline = "Refined Comfort in Nature's Lap",
                        ShortDescription = "A beautifully appointed boutique room with queen bed, garden view balcony, en-suite bathroom, and smart amenities.",
                        FullDescription = "Ideal for couples or solo travelers seeking a peaceful farm retreat. Includes premium queen mattress, high-speed Wi-Fi, air conditioning, artisanal tea/coffee maker, and access to shared estate walking paths and gazebos.",
                        PriceInINR = 2500,
                        PricingType = PricingType.PerNight,
                        Category = RentalCategory.Room,
                        MaxGuests = 3,
                        BaseGuests = 2,
                        ExtraGuestFee = 750,
                        BedroomCount = 1,
                        BathroomCount = 1,
                        SizeSqFt = 380,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = false,
                        DisplayOrder = 7
                    },
                    new RentalPackage
                    {
                        Name = "Deluxe Room",
                        Slug = "deluxe-room",
                        Tagline = "Elevated Luxury with Pool & Garden Vistas",
                        ShortDescription = "Spacious king-bed room with panoramic terrace, marble bathroom with rain shower, and lounge seating.",
                        FullDescription = "Wake up to mist-kissed views of the gardens and pool. Features a handcrafted teak king bed, walk-in dressing closet, 55-inch Smart TV with streaming, plush bathrobes, and complimentary welcome farm refreshments.",
                        PriceInINR = 3500,
                        PricingType = PricingType.PerNight,
                        Category = RentalCategory.Room,
                        MaxGuests = 4,
                        BaseGuests = 2,
                        ExtraGuestFee = 900,
                        BedroomCount = 1,
                        BathroomCount = 1,
                        SizeSqFt = 520,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1618773928121-c32242e63f39?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 8
                    },
                    new RentalPackage
                    {
                        Name = "Premium Suite",
                        Slug = "premium-suite",
                        Tagline = "The Presidential Suite with Private Jacuzzi & Solarium",
                        ShortDescription = "Ultra-luxurious master presidential suite featuring a private jacuzzi, wrap-around terrace, fireplace, and personal butler button.",
                        FullDescription = "The crown jewel of our accommodation. The Premium Suite features a private hydrotherapy jacuzzi tub overlooking the green canopy, an open wood-burning fireplace, a separate living parlor, walk-in double showers, and priority 24/7 butler attention.",
                        PriceInINR = 5000,
                        PricingType = PricingType.PerNight,
                        Category = RentalCategory.Room,
                        MaxGuests = 4,
                        BaseGuests = 2,
                        ExtraGuestFee = 1200,
                        BedroomCount = 1,
                        BathroomCount = 2,
                        SizeSqFt = 850,
                        CheckInTime = "14:00",
                        CheckOutTime = "11:00",
                        ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80",
                        IsActive = true,
                        IsFeatured = true,
                        DisplayOrder = 9
                    }
                };

                context.RentalPackages.AddRange(packages);
                await context.SaveChangesAsync();

                // Map PackageFacilities
                foreach (var pkg in packages)
                {
                    var selectedFacilities = pkg.Category switch
                    {
                        RentalCategory.EntireProperty => facilities,
                        RentalCategory.Mansion => facilities.Where(f => f.Category != "Outdoor" || f.Name.Contains("Lawn") || f.Name.Contains("Pool")).ToList(),
                        RentalCategory.OutdoorFacility when pkg.Name.Contains("Pool") => facilities.Where(f => f.Category == "Wellness" || f.Category == "Outdoor" || f.Category == "Comfort").ToList(),
                        RentalCategory.OutdoorFacility when pkg.Name.Contains("Lawn") => facilities.Where(f => f.Category == "Outdoor" || f.Category == "Security" || f.Category == "Comfort").ToList(),
                        RentalCategory.Room => facilities.Where(f => f.Category == "Comfort" || f.Category == "Wellness" || f.Category == "Service").ToList(),
                        _ => facilities.Take(6).ToList()
                    };

                    foreach (var fac in selectedFacilities)
                    {
                        context.PackageFacilities.Add(new PackageFacility
                        {
                            RentalPackageId = pkg.Id,
                            FacilityId = fac.Id
                        });
                    }
                }
                await context.SaveChangesAsync();
            }

            // 7. Seed Property Gallery Images
            if (!await context.PropertyImages.AnyAsync())
            {
                var allPackages = await context.RentalPackages.ToListAsync();
                var entirePkg = allPackages.FirstOrDefault(p => p.Slug == "entire-farmhouse");
                var poolPkg = allPackages.FirstOrDefault(p => p.Slug == "swimming-pool-only");
                var suitePkg = allPackages.FirstOrDefault(p => p.Slug == "premium-suite");

                context.PropertyImages.AddRange(
                    new PropertyImage { Title = "Aerial View of The Estate", ImageUrl = "https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80", Category = "Mansion", DisplayOrder = 1, RentalPackageId = entirePkg?.Id },
                    new PropertyImage { Title = "Sunken Fire Pit at Twilight", ImageUrl = "https://images.unsplash.com/photo-1542314831-068cd1dbfeeb?auto=format&fit=crop&w=1200&q=80", Category = "Night", DisplayOrder = 2, RentalPackageId = entirePkg?.Id },
                    new PropertyImage { Title = "Infinity Pool with Sun Loungers", ImageUrl = "https://images.unsplash.com/photo-1576013551627-0cc20b96c2a7?auto=format&fit=crop&w=1200&q=80", Category = "Pool", DisplayOrder = 3, RentalPackageId = poolPkg?.Id },
                    new PropertyImage { Title = "Presidential Master Bedroom", ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80", Category = "Rooms", DisplayOrder = 4, RentalPackageId = suitePkg?.Id },
                    new PropertyImage { Title = "Manicured Green Lawn Promenade", ImageUrl = "https://images.unsplash.com/photo-1564013799919-ab600027ffc6?auto=format&fit=crop&w=1200&q=80", Category = "Lawns", DisplayOrder = 5, RentalPackageId = entirePkg?.Id },
                    new PropertyImage { Title = "Al Fresco Dining Under the Stars", ImageUrl = "https://images.unsplash.com/photo-1533105079780-92b9be482077?auto=format&fit=crop&w=1200&q=80", Category = "Dining", DisplayOrder = 6, RentalPackageId = entirePkg?.Id },
                    new PropertyImage { Title = "Colonial Living Room & Fireplace", ImageUrl = "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80", Category = "Mansion", DisplayOrder = 7, RentalPackageId = entirePkg?.Id },
                    new PropertyImage { Title = "Private Jacuzzi Suite Bathroom", ImageUrl = "https://images.unsplash.com/photo-1584622650111-993a426fbf0a?auto=format&fit=crop&w=1200&q=80", Category = "Rooms", DisplayOrder = 8, RentalPackageId = suitePkg?.Id },
                    new PropertyImage { Title = "Evening Lighting Around the Pool", ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?auto=format&fit=crop&w=1200&q=80", Category = "Night", DisplayOrder = 9, RentalPackageId = poolPkg?.Id },
                    new PropertyImage { Title = "Gourmet Live Grill Setup", ImageUrl = "https://images.unsplash.com/photo-1555939594-58d7cb561ad1?auto=format&fit=crop&w=1200&q=80", Category = "Dining", DisplayOrder = 10, RentalPackageId = entirePkg?.Id }
                );
                await context.SaveChangesAsync();
            }

            // 8. Seed Sample Customer Reviews
            if (!await context.Reviews.AnyAsync())
            {
                var entirePkg = await context.RentalPackages.FirstOrDefaultAsync(p => p.Slug == "entire-farmhouse");
                var poolPkg = await context.RentalPackages.FirstOrDefaultAsync(p => p.Slug == "swimming-pool-only");
                var suitePkg = await context.RentalPackages.FirstOrDefaultAsync(p => p.Slug == "premium-suite");

                if (entirePkg != null)
                {
                    context.Reviews.Add(new Review
                    {
                        RentalPackageId = entirePkg.Id,
                        CustomerName = "Vikramaditya Singhania",
                        CustomerCity = "South Delhi",
                        Rating = 5,
                        Comment = "We booked the Entire Farmhouse for my parents' 50th anniversary. From the spotless infinity pool to the evening bonfire with acoustic music, it felt like an ultra-luxury private boutique resort. The butler staff was discrete, polite, and anticipatory. Unquestionably the finest estate rental near Delhi NCR.",
                        StayDate = DateTime.UtcNow.AddDays(-20),
                        IsApproved = true
                    });
                }

                if (poolPkg != null)
                {
                    context.Reviews.Add(new Review
                    {
                        RentalPackageId = poolPkg.Id,
                        CustomerName = "Ananya Roy & Friends",
                        CustomerCity = "Gurugram",
                        Rating = 5,
                        Comment = "Booked the 4-hour pool slot for a birthday celebration. The temperature-regulated pool was crystal clear, and the poolside cabana was super stylish for pictures. Total privacy and worth every rupee!",
                        StayDate = DateTime.UtcNow.AddDays(-12),
                        IsApproved = true
                    });
                }

                if (suitePkg != null)
                {
                    context.Reviews.Add(new Review
                    {
                        RentalPackageId = suitePkg.Id,
                        CustomerName = "Rohan & Meher Kapoor",
                        CustomerCity = "Mumbai",
                        Rating = 5,
                        Comment = "The Presidential Suite exceeded all expectations. The private jacuzzi facing the treetops at sunset was unforgettable. The farm-to-table dinner prepared by the private chef was Michelin-level.",
                        StayDate = DateTime.UtcNow.AddDays(-5),
                        IsApproved = true
                    });
                }
                await context.SaveChangesAsync();
            }

            // 9. Seed Sample Booking for the Customer
            if (!await context.Bookings.AnyAsync() && customerUser != null)
            {
                var pkg = await context.RentalPackages.FirstOrDefaultAsync(p => p.Slug == "deluxe-room");
                var bbqService = await context.AddonServices.FirstOrDefaultAsync(s => s.Name.Contains("BBQ"));

                if (pkg != null)
                {
                    var booking = new Booking
                    {
                        BookingReference = "EST-2026-DLX01",
                        UserId = customerUser.Id,
                        RentalPackageId = pkg.Id,
                        CustomerName = customerUser.FullName,
                        CustomerEmail = customerUser.Email!,
                        CustomerPhone = customerUser.PhoneNumber ?? "+91 98111 22334",
                        CheckInDate = DateTime.UtcNow.AddDays(10).Date,
                        CheckOutDate = DateTime.UtcNow.AddDays(12).Date,
                        DurationDaysOrNights = 2,
                        NumberOfGuests = 2,
                        BaseAmount = 7000,
                        ExtraGuestsAmount = 0,
                        ServicesAmount = bbqService?.PriceInINR ?? 3500,
                        TaxRate = 18,
                        TaxAmount = (7000 + (bbqService?.PriceInINR ?? 3500)) * 0.18m,
                        TotalAmount = (7000 + (bbqService?.PriceInINR ?? 3500)) * 1.18m,
                        Status = BookingStatus.Confirmed,
                        SpecialRequests = "Late evening arrival expected around 8 PM. Please have the room air-conditioned.",
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    };

                    context.Bookings.Add(booking);
                    await context.SaveChangesAsync();

                    if (bbqService != null)
                    {
                        context.BookingServices.Add(new BookingService
                        {
                            BookingId = booking.Id,
                            AddonServiceId = bbqService.Id,
                            Quantity = 1,
                            UnitPrice = bbqService.PriceInINR,
                            TotalPrice = bbqService.PriceInINR
                        });
                    }

                    context.Payments.Add(new Payment
                    {
                        BookingId = booking.Id,
                        TransactionId = "TXN_SIM_" + Guid.NewGuid().ToString("N")[..12].ToUpper(),
                        Amount = booking.TotalAmount,
                        Currency = "INR",
                        Status = PaymentStatus.Completed,
                        PaymentMethod = "SimulatedGateway",
                        PaidAt = DateTime.UtcNow.AddDays(-2)
                    });

                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
