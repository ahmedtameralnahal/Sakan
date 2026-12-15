using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IBookingInstallmentRepository
    {
        Task<List<BookingInstallment>> GetByBookingIdAsync(int bookingId);
        Task<BookingInstallment?> GetPastDueForGuestAsync(string guestId);
        Task<List<int>> GetDueIdsAsync(DateTime utcNow);
        Task<BookingInstallment?> GetByIdAsync(int id);
        Task LockAsync(int id);
        Task SaveChangesAsync();
        void ClearTracking();
    }
}
