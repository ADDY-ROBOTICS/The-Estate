/**
 * THE ESTATE - Client Script
 */

document.addEventListener('DOMContentLoaded', () => {
    // 1. Navbar Scroll Effect
    const navbar = document.querySelector('.navbar-estate');
    if (navbar) {
        window.addEventListener('scroll', () => {
            if (window.scrollY > 40) {
                navbar.classList.add('scrolled');
            } else {
                navbar.classList.remove('scrolled');
            }
        });
    }

    // 2. Gallery Category Filtering
    const filterBtns = document.querySelectorAll('.gallery-filter-btn');
    const galleryItems = document.querySelectorAll('.gallery-grid-item');

    filterBtns.forEach(btn => {
        btn.addEventListener('click', () => {
            filterBtns.forEach(b => b.classList.remove('active'));
            btn.classList.add('active');

            const filterValue = btn.getAttribute('data-filter');

            galleryItems.forEach(item => {
                const category = item.getAttribute('data-category');
                if (filterValue === 'all' || category === filterValue) {
                    item.style.display = 'block';
                } else {
                    item.style.display = 'none';
                }
            });
        });
    });

    // 3. Image Lightbox Modal
    const lightboxModal = document.getElementById('lightboxModal');
    const lightboxImg = document.getElementById('lightboxImg');
    const lightboxCaption = document.getElementById('lightboxCaption');

    if (lightboxModal && lightboxImg) {
        galleryItems.forEach(item => {
            item.addEventListener('click', () => {
                const img = item.querySelector('img');
                const title = item.getAttribute('data-title') || img.alt;
                lightboxImg.src = img.src;
                if (lightboxCaption) {
                    lightboxCaption.textContent = title;
                }
                const modal = new bootstrap.Modal(lightboxModal);
                modal.show();
            });
        });
    }

    // 4. Initialize Check-in/Check-out min dates
    const checkInInput = document.getElementById('checkInDate');
    const checkOutInput = document.getElementById('checkOutDate');

    if (checkInInput && checkOutInput) {
        const today = new Date().toISOString().split('T')[0];
        checkInInput.min = today;

        checkInInput.addEventListener('change', () => {
            const selectedCheckIn = new Date(checkInInput.value);
            selectedCheckIn.setDate(selectedCheckIn.getDate() + 1);
            checkOutInput.min = selectedCheckIn.toISOString().split('T')[0];

            if (checkOutInput.value && new Date(checkOutInput.value) <= new Date(checkInInput.value)) {
                checkOutInput.value = selectedCheckIn.toISOString().split('T')[0];
            }

            triggerPriceCalculation();
        });

        checkOutInput.addEventListener('change', () => {
            triggerPriceCalculation();
        });
    }

    // 5. Addon Services and Guest count change triggers
    const guestsInput = document.getElementById('numberOfGuests');
    if (guestsInput) {
        guestsInput.addEventListener('change', triggerPriceCalculation);
    }

    document.querySelectorAll('.addon-checkbox').forEach(chk => {
        chk.addEventListener('change', function () {
            const parentCard = this.closest('.addon-card');
            if (parentCard) {
                if (this.checked) {
                    parentCard.classList.add('selected');
                } else {
                    parentCard.classList.remove('selected');
                }
            }
            triggerPriceCalculation();
        });
    });

    document.querySelectorAll('.addon-qty').forEach(qty => {
        qty.addEventListener('input', triggerPriceCalculation);
    });
});

// Trigger dynamic price calculation via API
function triggerPriceCalculation() {
    const pkgIdEl = document.getElementById('rentalPackageId');
    const checkInEl = document.getElementById('checkInDate');
    const checkOutEl = document.getElementById('checkOutDate');
    const guestsEl = document.getElementById('numberOfGuests');

    if (!pkgIdEl || !checkInEl || !checkOutEl || !guestsEl) return;

    const packageId = pkgIdEl.value;
    const checkIn = checkInEl.value;
    const checkOut = checkOutEl.value;
    const guests = guestsEl.value;

    if (!packageId || !checkIn || !checkOut) return;

    // Collect selected addons
    const selectedServices = {};
    document.querySelectorAll('.addon-checkbox:checked').forEach(chk => {
        const id = chk.getAttribute('data-service-id');
        const qtyEl = document.querySelector(`.addon-qty[data-service-id="${id}"]`);
        const qty = qtyEl ? parseInt(qtyEl.value || '1') : 1;
        selectedServices[id] = qty;
    });

    const payload = {
        rentalPackageId: parseInt(packageId),
        checkInDate: checkIn,
        checkOutDate: checkOut,
        numberOfGuests: parseInt(guests || '1'),
        selectedServices: selectedServices
    };

    fetch('/Booking/CalculatePrice', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
        },
        body: JSON.stringify(payload)
    })
    .then(res => res.json())
    .then(data => {
        if (data.success && data.result) {
            updatePriceDisplay(data.result);
        }
    })
    .catch(err => console.error("Price calculation error:", err));
}

function updatePriceDisplay(result) {
    const formatINR = (val) => '₹' + Number(val).toLocaleString('en-IN', { maximumFractionDigits: 0 });

    const baseEl = document.getElementById('summaryBaseAmount');
    const extraGuestsEl = document.getElementById('summaryExtraGuests');
    const servicesEl = document.getElementById('summaryServicesAmount');
    const taxEl = document.getElementById('summaryTaxAmount');
    const totalEl = document.getElementById('summaryTotalAmount');
    const durationLabel = document.getElementById('summaryDurationLabel');

    if (baseEl) baseEl.textContent = formatINR(result.baseTotal);
    if (extraGuestsEl) extraGuestsEl.textContent = formatINR(result.extraGuestsTotal);
    if (servicesEl) servicesEl.textContent = formatINR(result.servicesTotal);
    if (taxEl) taxEl.textContent = formatINR(result.taxAmount);
    if (totalEl) totalEl.textContent = formatINR(result.grandTotal);
    if (durationLabel) durationLabel.textContent = `(${result.durationUnits} ${result.durationUnits > 1 ? 'days/nights' : 'day/night'})`;
}
