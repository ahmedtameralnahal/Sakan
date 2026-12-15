using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class BookingRepository : IBookingRepository
    {
        private readonly ApplicationDbContext _db;

        public BookingRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (bool Success, string Message, Booking? Data) GetById(int id)
        {
            try
            {
                var booking = _db.Set<Booking>().AsNoTracking().FirstOrDefault(b => b.Id == id);
                if (booking == null)
                    return (false, "Booking not found.", null);

                return (true, "", booking);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, Booking? Data) GetDetails(int id)
        {
            try
            {
                var booking = _db.Set<Booking>()
                    .AsNoTracking()
                    .Include(b => b.Listing)
                    .Include(b => b.Guest)
                    .Include(b => b.UserReviews)
                    .Include(b => b.Installments.OrderBy(i => i.Number))
                    .Include(b => b.StatusHistory.OrderBy(h => h.ChangedAt))
                    .FirstOrDefault(b => b.Id == id);

                if (booking == null)
                    return (false, "Booking not found.", null);

                return (true, "", booking);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, List<Booking> Data, int TotalCount) Search(
            BookingStatus? status, string? guestId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize)
        {
            try
            {
                var query = _db.Set<Booking>()
                    .AsNoTracking()
                    .Include(b => b.Listing)
                    .Include(b => b.Guest)
                    .AsQueryable();

                if (status.HasValue)
                    query = query.Where(b => b.Status == status.Value);

                if (!string.IsNullOrWhiteSpace(guestId))
                    query = query.Where(b => b.GuestId == guestId);

                if (fromUtc.HasValue)
                    query = query.Where(b => b.CheckIn >= fromUtc.Value);

                if (toUtc.HasValue)
                    query = query.Where(b => b.CheckIn <= toUtc.Value);

                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                var total = query.Count();
                var list = query
                    .OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .ToList();

                return (true, "", list, total);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<Booking>(), 0);
            }
        }

        public (bool Success, string Message, bool Data) HasConflict(int rentalUnitId, DateTime startUtc, DateTime endUtc)
        {
            try
            {
                var now = DateTime.UtcNow;

                var conflict = _db.Set<Booking>()
                    .AsNoTracking()
                    .Any(b => b.Listing.RentalUnitId == rentalUnitId
                              && (b.Status == BookingStatus.Confirmed
                                  || b.Status == BookingStatus.CheckedIn
                                  || (b.Status == BookingStatus.Pending && b.ExpiresAt > now))
                              && b.CheckIn < endUtc
                              && b.CheckOut > startUtc);

                return (true, "", conflict);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, false);
            }
        }

        public (bool Success, string Message, bool Data) HasConfirmedConflict(int rentalUnitId, DateTime startUtc, DateTime endUtc, int excludedBookingId)
        {
            try
            {
                var conflict = _db.Set<Booking>()
                    .AsNoTracking()
                    .Any(b => b.Id != excludedBookingId
                              && b.Listing.RentalUnitId == rentalUnitId
                              && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
                              && b.CheckIn < endUtc
                              && b.CheckOut > startUtc);

                return (true, "", conflict);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, false);
            }
        }

        public (bool Success, string Message) ChangeStatus(int bookingId, BookingStatus expectedOld, BookingStatus newStatus, string? changedById, string? reason, DateTime nowUtc)
        {
            try
            {
                var booking = _db.Set<Booking>().FirstOrDefault(b => b.Id == bookingId);
                if (booking == null)
                    return (false, "Booking not found.");

                if (booking.Status != expectedOld)
                    return (false, "Booking status has changed. Please refresh and try again.");

                booking.Status = newStatus;

                if (newStatus == BookingStatus.Confirmed)
                    booking.ConfirmedAt = nowUtc;

                if (newStatus == BookingStatus.Cancelled)
                {
                    booking.CancelledAt = nowUtc;
                    booking.CancelledById = changedById;
                }

                _db.Set<BookingStatusHistory>().Add(new BookingStatusHistory
                {
                    BookingId = booking.Id,
                    OldStatus = expectedOld,
                    NewStatus = newStatus,
                    ChangedById = changedById,
                    Reason = reason,
                    ChangedAt = nowUtc
                });

                _db.SaveChanges();
                _db.ChangeTracker.Clear();
                return (true, "Status updated.");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message);
            }
        }

        public (bool Success, string Message) LockRentalUnit(int rentalUnitId)
        {
            try
            {
                _db.Database.ExecuteSqlRaw("SELECT 1 FROM RentalUnits WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", rentalUnitId);
                return (true, "");
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message);
            }
        }

        public (bool Success, string Message, List<Booking> Data) GetPendingForHost(string hostId)
        {
            try
            {
                var list = _db.Set<Booking>()
                    .AsNoTracking()
                    .Include(b => b.Listing)
                    .Include(b => b.Guest)
                    .Where(b => b.Status == BookingStatus.Pending
                        && b.Listing.RentalUnit.Property.HostId == hostId)
                    .OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id)
                    .ToList();

                return (true, "", list);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<Booking>());
            }
        }

        public (bool Success, string Message, List<Booking> Data, int TotalCount) SearchForHost(
            string hostId, BookingStatus? status, int page, int pageSize)
        {
            try
            {
                var query = _db.Set<Booking>()
                    .AsNoTracking()
                    .Include(b => b.Listing)
                    .Include(b => b.Guest)
                    .Where(b => b.Listing.RentalUnit.Property.HostId == hostId);

                if (status.HasValue)
                    query = query.Where(b => b.Status == status.Value);

                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                var total = query.Count();
                var list = query
                    .OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .ToList();

                return (true, "", list, total);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<Booking>(), 0);
            }
        }
        public (bool Success, string Message, List<int> Data) GetDueBookingIds(BookingStatus status, DateTime nowUtc)
        {
            try
            {
                var query = _db.Set<Booking>()
                    .AsNoTracking()
                    .Where(b => b.Status == status);

                query = status switch
                {
                    BookingStatus.Pending => query.Where(b => b.ExpiresAt != null && b.ExpiresAt <= nowUtc),
                    BookingStatus.Confirmed => query.Where(b => b.CheckIn <= nowUtc),
                    BookingStatus.CheckedIn => query.Where(b => b.CheckOut <= nowUtc),
                    _ => query.Where(b => false)
                };

                var ids = query.OrderBy(b => b.Id).Select(b => b.Id).Take(200).ToList();
                return (true, "", ids);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<int>());
            }
        }
        public (bool Success, string Message) Add(Booking booking)
        {
            try
            {
                _db.Set<Booking>().Add(booking);
                _db.SaveChanges();
                _db.ChangeTracker.Clear();
                return (true, "Booking added.");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message);
            }
        }
    }
}