using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingStateMachine
    {
        private static readonly Dictionary<BookingStatus, BookingStatus[]> Allowed = new()
        {
            [BookingStatus.Pending] = new[] { BookingStatus.Confirmed, BookingStatus.Rejected, BookingStatus.Expired, BookingStatus.Cancelled },
            [BookingStatus.Confirmed] = new[] { BookingStatus.CheckedIn, BookingStatus.Cancelled },
            [BookingStatus.CheckedIn] = new[] { BookingStatus.Completed, BookingStatus.Cancelled }
        };

        private readonly IBookingRepository _bookingRepo;

        public BookingStateMachine(IBookingRepository bookingRepo)
        {
            _bookingRepo = bookingRepo;
        }

        public static bool CanTransition(BookingStatus from, BookingStatus to)
        {
            return Allowed.TryGetValue(from, out var targets) && targets.Contains(to);
        }

        // Does NOT open a transaction: the caller owns it.
        public (bool Success, string Message) Transition(int bookingId, BookingStatus newStatus, string? changedById, string? reason)
        {
            var current = _bookingRepo.GetById(bookingId);
            if (!current.Success || current.Data == null)
                return (false, current.Message);

            var oldStatus = current.Data.Status;

            if (!CanTransition(oldStatus, newStatus))
                return (false, $"Cannot change booking from {oldStatus} to {newStatus}.");

            return _bookingRepo.ChangeStatus(bookingId, oldStatus, newStatus, changedById, reason, DateTime.UtcNow);
        }
    }
}