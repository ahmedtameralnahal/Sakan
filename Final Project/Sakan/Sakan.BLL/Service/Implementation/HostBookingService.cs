using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.AvailabilityBlock;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostBookingService : IHostBookingService
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;
        private readonly IPaymentService _payments;
        private readonly IConversationService _conversations;
        private readonly IHostPenaltyService _penalties;

        public HostBookingService(ApplicationDbContext db, ITransactionManager transactions,
            BookingStateMachine states, IPaymentService payments,
            IConversationService conversations, IHostPenaltyService penalties)
        {
            _db = db; _transactions = transactions; _states = states; _payments = payments;
            _conversations = conversations; _penalties = penalties;
        }

        public (bool Success, string Message, List<BookingListItemVM> Data) GetRequests(string hostId)
        {
            var items = _db.Bookings.AsNoTracking()
                .Include(b => b.Listing).Include(b => b.Guest)
                .Where(b => b.Listing.RentalUnit.Property.HostId == hostId && b.Status == BookingStatus.Pending)
                .OrderBy(b => b.ExpiresAt).ThenByDescending(b => b.CreatedAt)
                .Select(b => ToItem(b)).ToList();
            return (true, "", items);
        }

        public (bool Success, string Message, List<BookingListItemVM> Data) GetBookings(string hostId)
        {
            var items = _db.Bookings.AsNoTracking()
                .Include(b => b.Listing).Include(b => b.Guest)
                .Where(b => b.Listing.RentalUnit.Property.HostId == hostId)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => ToItem(b)).ToList();
            return (true, "", items);
        }

        public (bool Success, string Message, BookingDetailsVM? Data) GetDetails(string hostId, int bookingId)
        {
            var b = _db.Bookings.AsNoTracking().Include(x => x.Listing).Include(x => x.Guest)
                .Include(x => x.StatusHistory).FirstOrDefault(x => x.Id == bookingId
                    && x.Listing.RentalUnit.Property.HostId == hostId);
            if (b == null) return (false, "Booking not found.", null);

            var vm = new BookingDetailsVM
            {
                Id = b.Id, ListingId = b.ListingId, ListingTitle = b.Listing.Title,
                GuestId = b.GuestId, Status = b.Status, CheckIn = b.CheckIn, CheckOut = b.CheckOut,
                NumberOfGuests = b.NumberOfGuests, HostApprovalRequired = b.HostApprovalRequired,
                Currency = b.Currency, RentalAmount = b.RentalAmount,
                SecurityDepositAmount = b.SecurityDepositAmount, TotalAmount = b.TotalAmount,
                CommissionRate = b.CommissionRate, ExpiresAt = b.ExpiresAt,
                CreatedAt = b.CreatedAt, ConfirmedAt = b.ConfirmedAt, CancelledAt = b.CancelledAt,
                History = b.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new BookingStatusHistoryVM
                {
                    OldStatus = h.OldStatus, NewStatus = h.NewStatus,
                    Reason = h.Reason, ChangedAt = h.ChangedAt
                }).ToList()
            };
            return (true, "", vm);
        }

        public (bool Success, string Message) Accept(string hostId, int bookingId)
        {
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || booking.Listing.RentalUnit.Property.HostId != hostId)
                return (false, "Booking not found.");
            if (booking.Status != BookingStatus.Pending)
                return (false, "This booking is no longer pending.");
            if (booking.ExpiresAt.HasValue && booking.ExpiresAt.Value <= DateTime.UtcNow)
                return (false, "The host response window has expired.");

            using var tx = _transactions.Begin();
            try
            {
                var transition = _states.Transition(bookingId, BookingStatus.Confirmed, hostId, "Accepted by host");
                if (!transition.Success) { tx.Rollback(); return transition; }

                var capture = _payments.CaptureRental(bookingId);
                if (!capture.Success) { tx.Rollback(); return (false, capture.Message); }

                var conversation = _conversations.CreateForBooking(bookingId).GetAwaiter().GetResult();
                if (!conversation.Success) { tx.Rollback(); return (false, conversation.Message); }

                tx.Commit();
                return (true, "Booking accepted.");
            }
            catch (Exception ex) { tx.Rollback(); return (false, ex.GetBaseException().Message); }
        }

        public (bool Success, string Message) Reject(string hostId, int bookingId)
        {
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || booking.Listing.RentalUnit.Property.HostId != hostId)
                return (false, "Booking not found.");
            if (booking.Status != BookingStatus.Pending)
                return (false, "This booking is no longer pending.");

            using var tx = _transactions.Begin();
            try
            {
                var transition = _states.Transition(bookingId, BookingStatus.Rejected, hostId, "Rejected by host");
                if (!transition.Success) { tx.Rollback(); return transition; }

                var release = _payments.ReleaseAuthorization(bookingId);
                if (!release.Success) { tx.Rollback(); return (false, release.Message); }

                tx.Commit();
                return (true, "Booking rejected.");
            }
            catch (Exception ex) { tx.Rollback(); return (false, ex.GetBaseException().Message); }
        }

        public (bool Success, string Message) Cancel(string hostId, int bookingId)
        {
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || booking.Listing.RentalUnit.Property.HostId != hostId)
                return (false, "Booking not found.");
            if (booking.Status != BookingStatus.Confirmed)
                return (false, "Only confirmed bookings can be cancelled by the host.");

            using var tx = _transactions.Begin();
            try
            {
                var refund = _payments.RefundForCancellation(bookingId, 100m);
                if (!refund.Success) { tx.Rollback(); return (false, refund.Message); }

                var transition = _states.Transition(bookingId, BookingStatus.Cancelled, hostId, "Cancelled by host");
                if (!transition.Success) { tx.Rollback(); return transition; }

                var hours = (booking.CheckIn - DateTime.UtcNow).TotalHours;
                var penalty = _penalties.CreateForHostCancellation(bookingId, hours);
                if (!penalty.Success) { tx.Rollback(); return penalty; }

                _db.AvailabilityBlocks.Add(new AvailabilityBlock
                {
                    RentalUnitId = booking.Listing.RentalUnitId,
                    StartDate = booking.CheckIn,
                    EndDate = booking.CheckOut,
                    BlockType = BlockType.HostCancellation,
                    Reason = "Host cancelled confirmed booking",
                    CreatedById = hostId,
                    BookingId = bookingId,
                    CreatedAt = DateTime.UtcNow
                });
                _db.SaveChanges();

                tx.Commit();
                return (true, "Booking cancelled. Guest received a 100% refund.");
            }
            catch (Exception ex) { tx.Rollback(); return (false, ex.GetBaseException().Message); }
        }

        private static BookingListItemVM ToItem(Booking b) => new()
        {
            Id = b.Id, ListingTitle = b.Listing.Title, GuestName = b.Guest.DisplayName,
            Status = b.Status, CheckIn = b.CheckIn, CheckOut = b.CheckOut,
            TotalAmount = b.TotalAmount, Currency = b.Currency, CreatedAt = b.CreatedAt
        };
    }
}
