using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostBookingCommandService : IHostBookingCommandService
    {
        private readonly IBookingRepository _bookings;
        private readonly IListingRepository _listings;
        private readonly IAvailabilityBlockRepository _blocks;
        private readonly BookingStateMachine _stateMachine;
        private readonly IPaymentService _payments;
        private readonly IHostPenaltyService _penalties;
        private readonly IConversationService _conversations;
        private readonly ITransactionManager _transactions;

        public HostBookingCommandService(
            IBookingRepository bookings,
            IListingRepository listings,
            IAvailabilityBlockRepository blocks,
            BookingStateMachine stateMachine,
            IPaymentService payments,
            IHostPenaltyService penalties,
            IConversationService conversations,
            ITransactionManager transactions)
        {
            _bookings = bookings;
            _listings = listings;
            _blocks = blocks;
            _stateMachine = stateMachine;
            _payments = payments;
            _penalties = penalties;
            _conversations = conversations;
            _transactions = transactions;
        }

        public async Task<(bool Success, string Message)> Accept(string hostId, int bookingId)
        {
            var owned = GetOwnedPendingBooking(hostId, bookingId);
            if (!owned.Success || owned.Data == null)
                return (false, owned.Message);

            var booking = owned.Data;
            var listing = _listings.GetById(booking.ListingId);
            if (!listing.Success || listing.Data == null)
                return (false, "Listing not found.");

            using var tx = _transactions.Begin();
            try
            {
                var lockResult = _bookings.LockRentalUnit(listing.Data.RentalUnitId);
                if (!lockResult.Success)
                {
                    tx.Rollback();
                    return (false, lockResult.Message);
                }

                var conflict = _bookings.HasConfirmedConflict(
                    listing.Data.RentalUnitId, booking.CheckIn, booking.CheckOut, booking.Id);
                if (!conflict.Success)
                {
                    tx.Rollback();
                    return (false, conflict.Message);
                }
                if (conflict.Data)
                {
                    tx.Rollback();
                    return (false, "These dates are already confirmed for another booking.");
                }

                var blockConflict = _blocks.HasOverlap(listing.Data.RentalUnitId, booking.CheckIn, booking.CheckOut);
                if (!blockConflict.Success)
                {
                    tx.Rollback();
                    return (false, blockConflict.Message);
                }
                if (blockConflict.Data)
                {
                    tx.Rollback();
                    return (false, "These dates are blocked and cannot be accepted.");
                }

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

        public Task<(bool Success, string Message)> Cancel(string hostId, int bookingId)
        {
            var owned = GetOwnedBooking(hostId, bookingId);
            if (!owned.Success || owned.Data == null)
                return Task.FromResult((false, owned.Message));

            var booking = owned.Data;

            if (booking.Status != BookingStatus.Confirmed)
                return Task.FromResult((false, "Only confirmed bookings can be cancelled."));

            if (booking.CheckIn <= DateTime.UtcNow)
                return Task.FromResult((false, "This booking has already started."));

            var listing = _listings.GetById(booking.ListingId);
            if (!listing.Success || listing.Data == null)
                return Task.FromResult((false, "Listing not found."));

            var hoursBeforeCheckIn = (booking.CheckIn - DateTime.UtcNow).TotalHours;

            using var tx = _transactions.Begin();
            try
            {
                var transition = _stateMachine.Transition(bookingId, BookingStatus.Cancelled, hostId, "Cancelled by host");
                if (!transition.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, transition.Message));
                }

                var refund = _payments.RefundForCancellation(bookingId, 100m);
                if (!refund.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, refund.Message));
                }

                var penalty = _penalties.CreateForHostCancellation(bookingId, hoursBeforeCheckIn);
                if (!penalty.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, penalty.Message));
                }

                var block = _blocks.Add(new AvailabilityBlock
                {
                    RentalUnitId = listing.Data.RentalUnitId,
                    StartDate = booking.CheckIn,
                    EndDate = booking.CheckOut,
                    BlockType = BlockType.HostCancellation,
                    Reason = "Host cancelled booking #" + bookingId,
                    CreatedById = hostId,
                    BookingId = bookingId,
                    CreatedAt = DateTime.UtcNow
                });
                if (!block.Success)
                {
                    tx.Rollback();
                    return Task.FromResult((false, block.Message));
                }

                tx.Commit();
                return Task.FromResult((true, "Booking cancelled. The guest was refunded in full."));
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return Task.FromResult((false, "Could not cancel the booking: " + ex.Message));
            }
        }

       
        private (bool Success, string Message, Booking? Data) GetOwnedBooking(string hostId, int bookingId)
        {
            var result = _bookings.GetById(bookingId);
            if (!result.Success || result.Data == null)
                return (false, "Booking not found.", null);

            var host = _listings.GetHostId(result.Data.ListingId);
            if (!host.Success || host.Data != hostId)
                return (false, "Booking not found.", null);

            return (true, "", result.Data);
        }

        private (bool Success, string Message, Booking? Data) GetOwnedPendingBooking(string hostId, int bookingId)
        {
            var owned = GetOwnedBooking(hostId, bookingId);
            if (!owned.Success || owned.Data == null)
                return owned;

            var booking = owned.Data;

            if (booking.Status != BookingStatus.Pending)
                return (false, "This request is no longer pending.", null);

            if (booking.ExpiresAt.HasValue && booking.ExpiresAt.Value <= DateTime.UtcNow)
                return (false, "This request has expired.", null);

            return (true, "", booking);
        }
    }
}