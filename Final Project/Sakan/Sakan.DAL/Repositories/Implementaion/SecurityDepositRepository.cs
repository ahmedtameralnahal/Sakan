using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class SecurityDepositRepository : ISecurityDepositRepository
    {
        private readonly ApplicationDbContext _context;
        public SecurityDepositRepository(ApplicationDbContext context) => _context = context;

        public Task<SecurityDeposit?> GetByBookingIdAsync(int bookingId) =>
            _context.SecurityDeposits.FirstOrDefaultAsync(d => d.BookingId == bookingId);

        public async Task AddAsync(SecurityDeposit deposit) =>
            await _context.SecurityDeposits.AddAsync(deposit);

        // Read-only snapshot (with the booking); the service re-loads each deposit by id before changing it.
        public Task<List<SecurityDeposit>> GetReleasableAsync(DateTime utcNow) =>
            _context.SecurityDeposits
                .AsNoTracking()
                .Include(d => d.Booking)
                .Where(d => d.Status == SecurityDepositStatus.Authorized
                            && d.Booking.DamageWindowEndsAt <= utcNow)
                .OrderBy(d => d.Id)
                .ToListAsync();

        public Task<SecurityDeposit?> GetByIdAsync(int id) =>
            _context.SecurityDeposits.FirstOrDefaultAsync(d => d.Id == id);

        public async Task<(List<SecurityDeposit> Items, int TotalCount)> GetPagedAsync(
            SecurityDepositStatus? status, int page, int pageSize)
        {
            IQueryable<SecurityDeposit> q = _context.SecurityDeposits.AsNoTracking();
            if (status.HasValue) q = q.Where(d => d.Status == status.Value);

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(d => d.AuthorizedAt).ThenByDescending(d => d.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, total);
        }

        public Task<int> CountByStatusAsync(SecurityDepositStatus status) =>
            _context.SecurityDeposits.CountAsync(d => d.Status == status);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        public void ClearTracking() => _context.ChangeTracker.Clear();
    }
}