using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class HostPayoutRepository : IHostPayoutRepository
    {
        private readonly ApplicationDbContext _context;
        public HostPayoutRepository(ApplicationDbContext context) => _context = context;

        public Task<HostPayout?> GetByBookingAndTypeAsync(int bookingId, PayoutType payoutType) =>
            _context.HostPayouts.FirstOrDefaultAsync(p => p.BookingId == bookingId && p.PayoutType == payoutType);

        public Task<List<HostPayout>> GetRentalPayoutsByBookingIdAsync(int bookingId) =>
            _context.HostPayouts
                .Where(p => p.BookingId == bookingId
                    && (p.PayoutType == PayoutType.RentalRelease || p.PayoutType == PayoutType.RentalInstallment))
                .OrderBy(p => p.Id)
                .ToListAsync();

        public Task<List<HostPayout>> GetByHostIdAsync(string hostId) =>
            _context.HostPayouts
                .AsNoTracking()
                .Where(p => p.HostId == hostId)
                .OrderByDescending(p => p.ScheduledAt)
                .ToListAsync();

        public async Task AddAsync(HostPayout payout) =>
            await _context.HostPayouts.AddAsync(payout);

        // Read-only snapshot: Pending and OnHold rental payouts whose release date has passed, oldest first.
        // OnHold is included so a payout whose dispute has been closed can go back into the queue.
        public Task<List<HostPayout>> GetDueRentalPayoutsAsync(DateTime utcNow) =>
            _context.HostPayouts
                .AsNoTracking()
                .Where(p => (p.PayoutType == PayoutType.RentalRelease || p.PayoutType == PayoutType.RentalInstallment)
                            && (p.Status == PayoutStatus.Pending || p.Status == PayoutStatus.OnHold)
                            && p.ScheduledAt <= utcNow)
                .OrderBy(p => p.ScheduledAt).ThenBy(p => p.Id)
                .ToListAsync();

        public Task<HostPayout?> GetByIdAsync(int id) =>
            _context.HostPayouts.FirstOrDefaultAsync(p => p.Id == id);

        public Task<HostPayout?> GetDetailsAsync(int id) =>
            _context.HostPayouts
                .AsNoTracking()
                .Include(p => p.Host)
                .Include(p => p.Transactions)
                .Include(p => p.PenaltyDeductions)
                .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<(List<HostPayout> Items, int TotalCount)> GetPagedAsync(
            PayoutStatus? status, PayoutType? type, string? hostQuery, int page, int pageSize)
        {
            IQueryable<HostPayout> q = _context.HostPayouts.AsNoTracking().Include(p => p.Host);
            if (status.HasValue) q = q.Where(p => p.Status == status.Value);
            if (type.HasValue) q = q.Where(p => p.PayoutType == type.Value);
            if (!string.IsNullOrWhiteSpace(hostQuery))
            {
                var s = hostQuery.Trim();
                q = q.Where(p => p.Host.FullName.Contains(s) || p.Host.Email.Contains(s));
            }

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(p => p.ScheduledAt).ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, total);
        }

        public Task<int> CountByStatusAsync(PayoutStatus status) =>
            _context.HostPayouts.CountAsync(p => p.Status == status);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        public void ClearTracking() => _context.ChangeTracker.Clear();
    }
}