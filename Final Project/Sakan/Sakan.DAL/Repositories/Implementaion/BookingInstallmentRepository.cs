using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class BookingInstallmentRepository : IBookingInstallmentRepository
    {
        private readonly ApplicationDbContext _db;

        public BookingInstallmentRepository(ApplicationDbContext db) => _db = db;

        public Task<List<BookingInstallment>> GetByBookingIdAsync(int bookingId) =>
            _db.BookingInstallments.Where(x => x.BookingId == bookingId)
                .OrderBy(x => x.Number).ToListAsync();

        public Task<BookingInstallment?> GetPastDueForGuestAsync(string guestId) =>
            _db.BookingInstallments.AsNoTracking()
                .Include(x => x.Booking).ThenInclude(b => b.PaymentAuthorization).ThenInclude(a => a!.PaymentMethod)
                .Where(x => x.Booking.GuestId == guestId
                    && x.Booking.Status == BookingStatus.Confirmed
                    && x.Status == BookingInstallmentStatus.PastDue
                    && x.GraceEndsAt > DateTime.UtcNow)
                .OrderBy(x => x.GraceEndsAt).ThenBy(x => x.Id)
                .FirstOrDefaultAsync();

        public Task<List<int>> GetDueIdsAsync(DateTime utcNow) =>
            _db.BookingInstallments.AsNoTracking()
                .Where(x => (x.Status == BookingInstallmentStatus.Pending || x.Status == BookingInstallmentStatus.PastDue)
                    && x.DueAt <= utcNow)
                .Where(x => x.Booking.Status == BookingStatus.Confirmed)
                .OrderBy(x => x.DueAt).ThenBy(x => x.Id)
                .Select(x => x.Id).ToListAsync();

        public Task<BookingInstallment?> GetByIdAsync(int id) =>
            _db.BookingInstallments
                .Include(x => x.Booking).ThenInclude(b => b.PaymentAuthorization)
                .Include(x => x.Booking).ThenInclude(b => b.SecurityDeposit)
                .Include(x => x.Booking).ThenInclude(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefaultAsync(x => x.Id == id);

        public async Task LockAsync(int id)
        {
            await _db.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM BookingInstallments WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", id);
        }

        public Task SaveChangesAsync() => _db.SaveChangesAsync();

        public void ClearTracking() => _db.ChangeTracker.Clear();
    }
}
