using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostBookingCommandService : IHostBookingCommandService
    {
        private readonly IBookingRepository _bookings;
        private readonly IListingRepository _listings;
        private readonly BookingStateMachine _stateMachine;
        private readonly IPaymentService _payments;
        private readonly IConversationService _conversations;
        private readonly ITransactionManager _transactions;

        public HostBookingCommandService(
            IBookingRepository bookings,
            IListingRepository listings,
            BookingStateMachine stateMachine,
            IPaymentService payments,
            IConversationService conversations,
            ITransactionManager transactions)
        {
            _bookings = bookings;
            _listings = listings;
            _stateMachine = stateMachine;
            _payments = payments;
            _conversations = conversations;
            _transactions = transactions;
        }

        public async Task<(bool Success, string Message)> Accept(string hostId, int bookingId)
        {
            var owned = GetOwnedPendingBooking(hostId, bookingId);
            if (!owned.Success || owned.Data == null)
                return (false, owned.Message);

            using var tx = _transactions.Begin();
            try
            {
                var transition = _stateMachine.Transition(bookingId, BookingStatus.Confirmed, hostId, "Accepted by host");
                if (!transition.Success)
                {
                    tx.Rollback();
                    return (false, transition.Message);
                }

                var capture = _payments.CaptureRental(bookingId);
                if (!capture.Success)
                {
                    tx.Rollback();
                    return (false, capture.Message);
                }

                var conversation = await _conversations.CreateForBooking(bookingId);
                if (!conversation.Success)
                {
                    tx.Rollback();
                    return (false, conversation.Message);
                }

                tx.Commit();
                return (true, "Booking accepted.");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return (false, "Could not accept the booking: " + ex.Message);
            }
        }

        public Task<(bool Success, string Message)> Reject(string hostId, int bookingId, string? reason)
        {
            var owned = GetOwnedPendingBooking(hostId, bookingId);
            if (!owned.Success || owned.Data == null)
                return Task.FromResult((false, owned.Message));

            var text = string.IsNullOrWhiteSpace(reason) ? "Rejected by host" : reason.Trim();

            using var tx = _transactions.Begin();
            try
            {
                var transition = _stateMachine.Transition(bookingId, BookingStatus.Rejected, hostId, text);
                if (!transition.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, transition.Message));
                }

                var release = _payments.ReleaseAuthorization(bookingId);
                if (!release.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, release.Message));
                }

                tx.Commit();
                return Task.FromResult((true, "Booking rejected."));
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return Task.FromResult((false, "Could not reject the booking: " + ex.Message));
            }
        }

        private (bool Success, string Message, Booking? Data) GetOwnedPendingBooking(string hostId, int bookingId)
        {
            var result = _bookings.GetById(bookingId);
            if (!result.Success || result.Data == null)
                return (false, "Booking not found.", null);

            var host = _listings.GetHostId(result.Data.ListingId);
            if (!host.Success || host.Data != hostId)
                return (false, "Booking not found.", null);

            var booking = result.Data;

            if (booking.Status != BookingStatus.Pending)
                return (false, "This request is no longer pending.", null);

            if (booking.ExpiresAt.HasValue && booking.ExpiresAt.Value <= DateTime.UtcNow)
                return (false, "This request has expired.", null);

            return (true, "", booking);
        }
    }
}