using System.Text.Json;
using Sakan.BLL.Helper;
using Microsoft.Extensions.Options;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingCommandService : IBookingCommandService
    {
        private readonly IBookingRepository _bookings;
        private readonly IListingRepository _listings;
        private readonly IPricingService _pricing;
        private readonly IAvailabilityService _availability;
        private readonly IPaymentService _payments;
        private readonly IUserProfileService _profiles;
        private readonly IConversationService _conversations;
        private readonly BookingStateMachine _stateMachine;
        private readonly ITransactionManager _transactions;
        private readonly IOptions<PlatformOptions> _options;

        public BookingCommandService(
            IBookingRepository bookings,
            IListingRepository listings,
            IPricingService pricing,
            IAvailabilityService availability,
            IPaymentService payments,
            IUserProfileService profiles,
            IConversationService conversations,
            BookingStateMachine stateMachine,
            ITransactionManager transactions,
            IOptions<PlatformOptions> options)
        {
            _bookings = bookings;
            _listings = listings;
            _pricing = pricing;
            _availability = availability;
            _payments = payments;
            _profiles = profiles;
            _conversations = conversations;
            _stateMachine = stateMachine;
            _transactions = transactions;
            _options = options;
        }

        public async Task<(bool Success, string Message, int? Data)> Create(string guestId, CreateBookingVM model)
        {
            if (model.NumberOfGuests < 1)
                return (false, "Number of guests must be at least 1.", null);

            var cairoToday = EgyptTime.ToCairo(DateTime.UtcNow).Date;
            if (model.CheckInDate.Date < cairoToday)
                return (false, "Check-in date cannot be in the past.", null);

            if (model.CheckOutDate.Date <= model.CheckInDate.Date)
                return (false, "Check-out must be after check-in.", null);

            var eligibility = await _profiles.GetEligibility(guestId);
            if (!eligibility.Success || eligibility.Data == null)
                return (false, "Could not verify your account eligibility.", null);
            if (!eligibility.Data.CanBook)
                return (false, "Your account is not allowed to book yet. Please complete your verification.", null);

            var listingResult = _listings.GetDetails(model.ListingId);
            if (!listingResult.Success || listingResult.Data == null)
                return (false, listingResult.Message, null);

            var listing = listingResult.Data;

            if (listing.Status != ListingStatus.Published || !listing.RentalUnit.IsActive)
                return (false, "This listing is not available for booking.", null);

            var genderPreference = listing.RentalUnit.Property.GenderPreference;
            if (genderPreference.HasValue)
            {
                if (!eligibility.Data.IsIdentityVerified)
                    return (false, "This listing requires identity verification before booking.", null);

                var requiredGender = genderPreference.Value == GenderPreference.MaleOnly ? Gender.Male : Gender.Female;
                if (eligibility.Data.Gender != requiredGender)
                    return (false, "Your verified gender does not match this listing's eligibility requirements.", null);
            }

            if (model.NumberOfGuests > listing.RentalUnit.MaxGuests)
                return (false, $"This unit allows up to {listing.RentalUnit.MaxGuests} guests.", null);

            var host = _listings.GetHostId(listing.Id);
            if (!host.Success)
                return (false, host.Message, null);
            if (host.Data == guestId)
                return (false, "You cannot book your own listing.", null);

            var checkIn = EgyptTime.ToUtc(model.CheckInDate.Date + listing.CheckInTime.ToTimeSpan());
            var checkOut = EgyptTime.ToUtc(model.CheckOutDate.Date + listing.CheckOutTime.ToTimeSpan());
            if (checkIn <= DateTime.UtcNow)
                return (false, "The listing's check-in time has already passed for this date.", null);

            var quoteResult = await _pricing.Quote(listing.Id, model.CheckInDate, model.CheckOutDate);
            if (!quoteResult.Success || quoteResult.Data == null)
                return (false, quoteResult.Message, null);

            var quote = quoteResult.Data;

            using var tx = _transactions.Begin();
            try
            {
                var lockResult = _bookings.LockRentalUnit(listing.RentalUnitId);
                if (!lockResult.Success)
                {
                    tx.Rollback();
                    return (false, lockResult.Message, null);
                }

                var available = await _availability.IsAvailable(listing.RentalUnitId, checkIn, checkOut);
                if (!available.Success)
                {
                    tx.Rollback();
                    return (false, available.Message, null);
                }
                if (!available.Data)
                {
                    tx.Rollback();
                    return (false, "These dates are no longer available.", null);
                }

                var now = DateTime.UtcNow;
                var booking = new Booking
                {
                    ListingId = listing.Id,
                    GuestId = guestId,
                    CancellationPolicyId = listing.CancellationPolicyId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    NumberOfGuests = model.NumberOfGuests,
                    PricingBreakdown = JsonSerializer.Serialize(quote),
                    RentalAmount = quote.BaseAmount,
                    SecurityDepositAmount = quote.SecurityDepositAmount,
                    CommissionRate = quote.CommissionRate,
                    Currency = listing.Currency,
                    Status = BookingStatus.Pending,
                    HostApprovalRequired = listing.RequiresHostApproval,
                    ExpiresAt = listing.RequiresHostApproval ? now.AddHours(_options.Value.PendingApprovalHours) : null,
                    IssueWindowEndsAt = checkIn.AddHours(_options.Value.IssueWindowHours),
                    DamageWindowEndsAt = checkOut.AddHours(_options.Value.DamageWindowHours),
                    CreatedAt = now
                };

                booking.Installments = BookingInstallmentCalculator.CreateMonthlyPlan(
                    0, quote.BaseAmount, model.CheckInDate, model.CheckOutDate, now);

                booking.StatusHistory.Add(new BookingStatusHistory
                {
                    OldStatus = null,
                    NewStatus = BookingStatus.Pending,
                    ChangedById = guestId,
                    Reason = "Booking created",
                    ChangedAt = now
                });

                var add = _bookings.Add(booking);
                if (!add.Success)
                {
                    tx.Rollback();
                    return (false, add.Message, null);
                }

                var payment = _payments.Authorize(booking.Id, model.PaymentMethodId);
                if (!payment.Success)
                {
                    tx.Rollback();
                    return (false, payment.Message, null);
                }

                var conversation = await _conversations.CreateForBooking(booking.Id);
                if (!conversation.Success)
                {
                    tx.Rollback();
                    return (false, conversation.Message, null);
                }

                if (!listing.RequiresHostApproval)
                {
                    var confirm = _stateMachine.Transition(booking.Id, BookingStatus.Confirmed, guestId, "Auto-confirmed");
                    if (!confirm.Success)
                    {
                        tx.Rollback();
                        return (false, confirm.Message, null);
                    }

                    var capture = _payments.CaptureRental(booking.Id);
                    if (!capture.Success)
                    {
                        tx.Rollback();
                        return (false, capture.Message, null);
                    }
                }

                tx.Commit();

                var message = listing.RequiresHostApproval
                    ? "Booking request sent. The host has 24 hours to respond."
                    : "Booking confirmed.";
                return (true, message, booking.Id);
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return (false, "Could not create the booking: " + ex.Message, null);
            }
        }
    }
}