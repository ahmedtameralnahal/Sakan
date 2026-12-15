using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IBookingRepository
    {
        (bool Success, string Message, Booking? Data) GetById(int id);

        (bool Success, string Message, Booking? Data) GetDetails(int id);

        (bool Success, string Message, List<Booking> Data, int TotalCount) Search(
            BookingStatus? status, string? guestId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize);

        (bool Success, string Message, bool Data) HasConflict(int rentalUnitId, DateTime startUtc, DateTime endUtc);
        (bool Success, string Message, bool Data) HasConfirmedConflict(int rentalUnitId, DateTime startUtc, DateTime endUtc, int excludedBookingId);

        (bool Success, string Message) ChangeStatus(int bookingId, BookingStatus expectedOld, BookingStatus newStatus, string? changedById, string? reason, DateTime nowUtc);
        (bool Success, string Message) LockRentalUnit(int rentalUnitId);
        (bool Success, string Message, List<int> Data) GetDueBookingIds(BookingStatus status, DateTime nowUtc);
        (bool Success, string Message, List<Booking> Data) GetPendingForHost(string hostId);
        (bool Success, string Message, List<Booking> Data, int TotalCount) SearchForHost(string hostId, BookingStatus? status, int page, int pageSize);
        (bool Success, string Message) Add(Booking booking);
    }
}