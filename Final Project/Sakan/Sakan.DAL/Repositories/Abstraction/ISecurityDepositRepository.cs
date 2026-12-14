using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal interface ISecurityDepositRepository
    {
        Task<SecurityDeposit?> GetByBookingIdAsync(int bookingId);
        Task AddAsync(SecurityDeposit deposit);
        Task<List<SecurityDeposit>> GetReleasableAsync(DateTime utcNow);

        Task<SecurityDeposit?> GetByIdAsync(int id);   // tracked (for release)
        Task<(List<SecurityDeposit> Items, int TotalCount)> GetPagedAsync(
            SecurityDepositStatus? status, int page, int pageSize);
        Task<int> CountByStatusAsync(SecurityDepositStatus status);
        Task SaveChangesAsync();
        void ClearTracking();   // drops every tracked entity so a failed item cannot leak into the next one
    }
}