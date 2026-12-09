# THE ESTATE — Luxury Farmhouse & Private Villa Rental Platform

**THE ESTATE** is a full-stack, commercial-grade luxury hospitality rental and booking web platform built with **C#, ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server / SQLite, and ASP.NET Core Identity**.

Located at **Ring Road, Near 200ft, Malola, Bhilwara, Rajasthan** (Concierge: `+91 96608 46577`), THE ESTATE allows guests to rent an entire 5-acre private sanctuary or independently book individual facilities such as the British-colonial heritage mansion, temperature-regulated infinity pool, manicured lawns, and presidential suites.

---

## 🏛️ Brand & Luxury Design Aesthetic
- **Color Palette:**
  - **Forest Green:** `#163D32` (Royal primary shade)
  - **Dark Forest / Charcoal:** `#0D231C` / `#232B28`
  - **Warm Cream / Sand:** `#F8F5EF` / `#F1ECE1`
  - **Champagne Gold:** `#C6A66B` / `#D4AF37`
  - **Clean White:** `#FFFFFF`
- **Typography:**
  - Headings: *Cormorant Garamond* (Bespoke Serif)
  - Body: *Plus Jakarta Sans* (Clean, modern geometry)
- **Features:** Floating booking search bar, hover zoom effects, glassmorphic navbar, floating WhatsApp concierge, lightbox gallery, interactive Bhilwara map, and responsive layouts across all viewports.

---

## 💎 Rental Options & Standard INR Tariffs
All tariffs and cover photos are editable by administrators through the Admin Dashboard:
1. **Entire Farmhouse (5 Acres Buyout):** ₹25,000 / day
2. **Mansion Only (5 En-suite Bedrooms):** ₹15,000 / day
3. **Swimming Pool Only (Infinity Pool & Sun Deck):** ₹5,000 / 4 hours
4. **Pool + Mansion:** ₹20,000 / day
5. **Garden/Lawn Only (5-Acre Manicured Grounds):** ₹7,000 / 4 hours
6. **Garden + Mansion:** ₹19,000 / day
7. **Standard Room:** ₹2,500 / night
8. **Deluxe Room:** ₹3,500 / night
9. **Premium Suite (Presidential with Private Jacuzzi):** ₹5,000 / night

---

## ⚡ Intelligent Booking & Conflict Prevention Engine
- **Hierarchy Blocking:**
  - Reserving the **Entire Farmhouse** automatically blocks overlapping dates for **all** facilities, lawns, pool, and rooms.
  - Reserving the **Mansion Only** automatically blocks the Entire Farmhouse, Mansion combos, and individual suites.
  - Reserving an individual suite blocks the Entire Farmhouse and Mansion buyouts.
  - Hourly slots for Swimming Pool and Lawn validate morning, afternoon, and evening slots independently.
- **Dynamic Backend Recalculation:**
  - Base rental tariff × duration (days, nights, or 4h slot).
  - Extra guests surcharge beyond included base capacity.
  - Bespoke add-on experiences (Live BBQ Grill Master ₹3,500, Private Chef Gourmet Catering ₹2,500/person, Luxury Event Fairy Light & Floral Decor ₹6,000, Evening Bonfire & Acoustic Setup ₹2,500, Orthopedic Extra Bedding ₹1,000/bed, Early/Late Flex Hours ₹1,500/hr).
  - Configurable GST Tax (18% default, customizable in Admin Settings).
  - **Server-Side Verification:** All totals are computed securely on the backend before creating bookings and charging payments.

---

## 💳 Payment Gateway Integration
- **Razorpay Integration (Test & Live Modes):** Official checkout modal using standard order generation and SHA-256 HMAC signature verification. Configure your `RazorpayKeyId` and `RazorpayKeySecret` in **Admin → Tax & Settings** or environment variables.
- **Simulated Test Payment Mode:** High-fidelity simulated payment gateway fallback when demo keys are active, with instant verification, transaction IDs (`TXN_SIM_...`), and booking confirmation.
- **Security:** Zero storage of sensitive credit card numbers or CVVs.

---

## 👤 User & Admin Portals
### Guest & Member Experience
- Secure registration and login via ASP.NET Core Identity (`dbo.AspNetUsers`).
- **Guest Dashboard:** Overview of upcoming trips, completed stays, and membership status.
- **My Reservations:** Reservation cards, direct invoice access, and self-service cancellation with policy validation.
- **Official Tax Invoice:** Itemized GST breakdown (CGST 9% + SGST 9%), printable and savable as PDF.

### Administrator Control Center (`/Admin`)
- **Executive Overview:** Revenue analytics, total bookings, active bookings, unread messages, Chart.js revenue trend, and package distribution.
- **Bookings Management:** Filter by status (`Confirmed`, `Pending`, `Cancelled`, `Completed`), customer search, and status updates.
- **Rental Packages & Tariffs:** Edit prices, guest capacities, extra guest fees, descriptions, upload cover photos, and toggle active state.
- **Gallery & Photos (`/Admin/Images`):** Upload real farmhouse photos directly from your computer (`wwwroot/uploads/`), assign categories, and manage gallery items.
- **Facilities & Amenities:** Manage property highlights and features.
- **Add-On Services:** Adjust prices and active toggles for experiences.
- **Availability Block Manager:** Manually block specific date ranges for maintenance or private VIP reservations.
- **Guest Inquiries & Registered Users:** Read contact form submissions (`/Admin/Messages`) and inspect registered accounts (`/Admin/Customers`).
- **Tax & Platform Settings:** Modify GST percentage, property address/contact details, cancellation policies, and Razorpay API keys.

---

## 🔐 Pre-Seeded Default Accounts

| Role | Email | Password |
|---|---|---|
| **Administrator** | `admin@theestate.com` | `Admin@123` |
| **Customer** | `customer@theestate.com` | `Customer@123` |

*Quick one-click login buttons are also provided directly on the `/Account/Login` page for seamless testing.*

---

## 🚀 Running the Project

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server Express (`.\SQLEXPRESS`) or SQLite

### Run Command
```bash
dotnet run
```
The application will start, automatically create/seed `TheEstateDb` on SQL Server (or `TheEstate.db` when set to SQLite), and listen on `http://localhost:5000`.

### Database Provider Configuration
In `appsettings.json`, you can toggle between SQL Server and SQLite:
```json
{
  "DatabaseProvider": "SqlServer",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=TheEstate.db",
    "SqlServerConnection": "Server=.\\SQLEXPRESS;Database=TheEstateDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

---

## 📁 Project Architecture
```
The-Estate/
├── Controllers/
│   ├── HomeController.cs        # Home, About, Contact, Pricing, Gallery, FAQs, Policies
│   ├── RentalsController.cs     # Explore Spaces, Filtering, Package Details
│   ├── BookingController.cs     # Booking form, Ajax Pricing, Availability, Checkout, Invoice
│   ├── AccountController.cs     # Identity Login, Register, Guest Dashboard, My Bookings
│   └── AdminController.cs       # Dashboard, Bookings, Packages, Images, Customers, Settings
├── Models/
│   ├── ApplicationUser.cs       # Custom Identity user
│   ├── RentalPackage.cs         # 9 rental options, tariffs, capacities, categories
│   ├── Facility.cs              # Estate amenities & package relations
│   ├── AddonService.cs          # BBQ, Chef, Bonfire, Decor, Bedding
│   ├── Booking.cs               # Reservations, hierarchy status, tax breakdown
│   ├── BookingService.cs        # Junction table for selected add-on services
│   ├── Payment.cs               # Razorpay & Simulated transaction records
│   ├── Review.cs                # Verified customer testimonials
│   ├── BlockedDate.cs           # Scheduled calendar maintenance blocks
│   ├── ContactMessage.cs        # Inbound guest inquiries
│   └── SiteSetting.cs           # GST tax rates, contact info, policies, Razorpay keys
├── Services/
│   ├── IPricingService.cs       # Secure server-side dynamic price calculator
│   ├── IAvailabilityService.cs  # Conflict & hierarchy double-booking prevention
│   ├── IPaymentService.cs       # Razorpay order creator, verifier & simulated gateway
│   └── ISiteSettingsService.cs  # Live contact, address & platform configuration helper
├── ViewModels/                  # Strongly-typed models for views & forms
├── Views/
│   ├── Shared/                  # _Layout, _AdminLayout, _ValidationScriptsPartial
│   ├── Home/                    # Index, About, Contact, Pricing, Gallery, FAQ, Terms, Privacy
│   ├── Rentals/                 # Explore Index, Package Details
│   ├── Booking/                 # Create, Checkout, Confirmation, Tax Invoice
│   ├── Account/                 # Login, Register, Dashboard, MyBookings, AccessDenied
│   └── Admin/                   # Dashboard, Bookings, Packages, Images, Customers, Settings
├── wwwroot/
│   ├── css/site.css             # Luxury styling, typography, cards, animations
│   ├── css/admin.css            # Admin portal styling
│   └── js/site.js               # Dynamic price calculator client, lightbox, filters
├── Dockerfile                   # Containerized .NET 10 release build
└── Program.cs                   # App configuration, DI, Identity, Seeding
```
