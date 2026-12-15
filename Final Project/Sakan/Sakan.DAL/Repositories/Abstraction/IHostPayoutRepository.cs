using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface IHostPayoutRepository
    {
        Task<HostPayout?> GetByBookingAndTypeAsync(int bookingId, PayoutType payoutType);
        Task<List<HostPayout>> GetRentalPayoutsByBookingIdAsync(int bookingId);
        Task<List<HostPayout>> GetByHostIdAsync(string hostId);
        Task AddAsync(HostPayout payout);
        Task<List<HostPayout>> GetDueRentalPayoutsAsync(DateTime utcNow);

        Task<HostPayout?> GetByIdAsync(int id);       // tracked (for release)
        Task<HostPayout?> GetDetailsAsync(int id);    // read-only + Host, Transactions, PenaltyDeductions
        Task<(List<HostPayout> Items, int TotalCount)> GetPagedAsync(
            PayoutStatus? status, PayoutType? type, string? hostQuery, int page, int pageSize);
        Task<int> CountByStatusAsync(PayoutStatus status);
        Task SaveChangesAsync();
        void ClearTracking();   // drops every tracked entity so a failed item cannot leak into the next one
    }
}