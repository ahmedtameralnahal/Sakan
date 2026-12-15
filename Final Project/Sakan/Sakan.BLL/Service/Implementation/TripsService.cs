using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class TripsService : ITripsService
    {
        private readonly IBookingRepository _bookings;
        private readonly IRefundRuleService _refundRules;
        private readonly BookingStateMachine _stateMachine;
        private readonly IPaymentService _payments;
        private readonly ITransactionManager _transactions;

        public TripsService(
            IBookingRepository bookings,
            IRefundRuleService refundRules,
            BookingStateMachine stateMachine,
            IPaymentService payments,
            ITransactionManager transactions)
        {
            _bookings = bookings;
            _refundRules = refundRules;
            _stateMachine = stateMachine;
            _payments = payments;
            _transactions = transactions;
        }

        public (bool Success, string Message, List<BookingListItemVM> Data, int TotalCount) GetMyTrips(string guestId, int page, int pageSize)
        {
            if (string.IsNullOrWhiteSpace(guestId))
                return (false, "User not found.", new List<BookingListItemVM>(), 0);

            var result = _bookings.Search(null, guestId, null, null, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<BookingListItemVM>(), 0);

            var list = result.Data.Select(b => new BookingListItemVM
            {
                Id = b.Id,
                ListingTitle = b.Listing.Title,
                Status = b.Status,
                CheckIn = b.CheckIn,
                CheckOut = b.CheckOut,
                TotalAmount = b.TotalAmount,
                Currency = b.Currency,
                CreatedAt = b.CreatedAt
            }).ToList();

            return (true, "", list, result.TotalCount);
        }

        public (bool Success, string Message, TripDetailsVM? Data) GetDetails(int bookingId, string guestId)
        {
            var result = _bookings.GetDetails(bookingId);
            if (!result.Success || result.Data == null || result.Data.GuestId != guestId)
                return (false, "Booking not found.", null);

            var b = result.Data;

            var vm = new TripDetailsVM
            {
                Booking = new BookingDetailsVM
                {
                    Id = b.Id,
                    ListingId = b.ListingId,
                    ListingTitle = b.Listing.Title,
                    GuestId = b.GuestId,
                    Status = b.Status,
                    HasReviewed = b.UserReviews.Any(r => r.ReviewerId == guestId),
                    CheckIn = b.CheckIn,
                    CheckOut = b.CheckOut,
                    NumberOfGuests = b.NumberOfGuests,
                    HostApprovalRequired = b.HostApprovalRequired,
                    Currency = b.Currency,
                    RentalAmount = b.RentalAmount,
                    SecurityDepositAmount = b.SecurityDepositAmount,
                    TotalAmount = b.TotalAmount,
                    CommissionRate = b.CommissionRate,
                    ExpiresAt = b.ExpiresAt,
                    IssueWindowEndsAt = b.IssueWindowEndsAt,
                    DamageWindowEndsAt = b.DamageWindowEndsAt,
                    CreatedAt = b.CreatedAt,
                    ConfirmedAt = b.ConfirmedAt,
                    CancelledAt = b.CancelledAt,
                    Installments = b.Installments.OrderBy(i => i.Number).Select(i => new BookingInstallmentVM
                    {
                        Number = i.Number,
                        Amount = i.Amount,
                        DueAt = i.DueAt,
                        GraceEndsAt = i.GraceEndsAt,
                        PaidAt = i.PaidAt,
                        Status = i.Status.ToString()
                    }).ToList(),
                    History = b.StatusHistory.Select(h => new BookingStatusHistoryVM
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        Reason = h.Reason,
                        ChangedAt = h.ChangedAt
                    }).ToList()
                },
                CanCancel = IsCancellable(b.Status, b.CheckIn)
            };

            if (vm.CanCancel)
            {
                var refund = GetRefundPercentage(b.CancellationPolicyId, b.CheckIn);
                vm.RefundPercentage = refund.Success ? refund.Percentage : 0;
            }

            return (true, "", vm);
        }

        public (bool Success, string Message) Cancel(int bookingId, string guestId)
        {
            var result = _bookings.GetById(bookingId);
            if (!result.Success || result.Data == null || result.Data.GuestId != guestId)
                return (false, "Booking not found.");

            var booking = result.Data;

            if (!IsCancellable(booking.Status, booking.CheckIn))
                return (false, "This booking can no longer be cancelled.");

            var refund = GetRefundPercentage(booking.CancellationPolicyId, booking.CheckIn);
            if (!refund.Success)
                return (false, refund.Message);

            using var tx = _transactions.Begin();
            try
            {
                var transition = _stateMachine.Transition(bookingId, BookingStatus.Cancelled, guestId, "Cancelled by guest");
                if (!transition.Success)
                {
                    tx.Rollback();
                    return (false, transition.Message);
                }

                var payment = _payments.RefundForCancellation(bookingId, refund.Percentage);
                if (!payment.Success)
                {
                    tx.Rollback();
                    return (false, payment.Message);
                }

                tx.Commit();
                return (true, "Your booking was cancelled.");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return (false, "Could not cancel the booking: " + ex.Message);
            }
        }

        // The guest can cancel only a Confirmed booking before check-in.
        // A Pending booking is not cancelled by the guest: the host answers or it expires.
        private static bool IsCancellable(BookingStatus status, DateTime checkInUtc)
        {
            return status == BookingStatus.Confirmed && checkInUtc > DateTime.UtcNow;
        }

        private (bool Success, string Message, decimal Percentage) GetRefundPercentage(int policyId, DateTime checkInUtc)
        {
            var hours = (checkInUtc - DateTime.UtcNow).TotalHours;
            return _refundRules.GetRefundPercentage(policyId, hours);
        }
    }
}