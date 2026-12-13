using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest)]
    public class BookController : UserBaseController
    {
        private readonly IBookingCommandService _commands;
        private readonly IPricingService _pricing;
        private readonly IListingService _listings;
        private readonly IUserProfileService _profiles;
        private readonly IMyPaymentMethodService _paymentMethods;

        public BookController(
            IBookingCommandService commands,
            IPricingService pricing,
            IListingService listings,
            IUserProfileService profiles,
            IMyPaymentMethodService paymentMethods)
        {
            _commands = commands;
            _pricing = pricing;
            _listings = listings;
            _profiles = profiles;
            _paymentMethods = paymentMethods;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int listingId, DateTime checkIn, DateTime checkOut, int guests = 1)
        {
            var form = new CreateBookingVM
            {
                ListingId = listingId,
                CheckInDate = checkIn,
                CheckOutDate = checkOut,
                NumberOfGuests = guests
            };

            var listing = _listings.GetDetails(listingId);
            if (!listing.Success || listing.Data == null)
            {
                TempData["Error"] = "Listing not found.";
                return RedirectToAction("Index", "Home");
            }

            var vm = new BookCreateVM
            {
                Form = form,
                ListingTitle = listing.Data.Title,
                RequiresHostApproval = listing.Data.RequiresHostApproval
            };

            var quote = await _pricing.Quote(listingId, checkIn, checkOut);
            if (quote.Success)
                vm.Quote = quote.Data;
            else
                vm.QuoteError = quote.Message;

            var methods = _paymentMethods.GetMine(CurrentUserId);
            vm.PaymentMethods = methods.Success
                ? methods.Data.Where(m => !m.IsExpired).ToList()
                : new List<Sakan.BLL.ModelVM.Accounts.PaymentMethodVM>();

            var usableMethod = vm.PaymentMethods
                .Where(m => quote.Success && quote.Data != null && m.Balance >= quote.Data.TotalAmount)
                .OrderByDescending(m => m.IsDefault)
                .ThenBy(m => m.Id)
                .FirstOrDefault();

            if (usableMethod != null)
            {
                form.PaymentMethodId = usableMethod.Id;
                vm.HasDefaultPaymentMethod = true;
            }
            else
            {
                form.PaymentMethodId = 0;
                vm.HasDefaultPaymentMethod = false;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingVM form)
        {
            if (form.PaymentMethodId <= 0)
            {
                TempData["Error"] = "Please select a payment method with sufficient balance.";
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            var quote = await _pricing.Quote(form.ListingId, form.CheckInDate, form.CheckOutDate);
            if (!quote.Success || quote.Data == null)
            {
                TempData["Error"] = quote.Message;
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            var paymentMethods = _paymentMethods.GetMine(CurrentUserId);
            var selectedMethod = paymentMethods.Success
                ? paymentMethods.Data.FirstOrDefault(m => m.Id == form.PaymentMethodId && !m.IsExpired)
                : null;

            if (selectedMethod == null)
            {
                TempData["Error"] = "Please select an active payment method.";
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            if (selectedMethod.Balance < quote.Data.TotalAmount)
            {
                TempData["Error"] = "The selected payment method has insufficient balance.";
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            var result = await _commands.Create(CurrentUserId, form);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Create), new
                {
                    listingId = form.ListingId,
                    checkIn = form.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOut = form.CheckOutDate.ToString("yyyy-MM-dd"),
                    guests = form.NumberOfGuests
                });
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Details", "Trips", new { id = result.Data });
        }
    }
}