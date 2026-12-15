using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class FinanceBookingRepository : IFinanceBookingRepository
    {
        private readonly ApplicationDbContext _context;
        public FinanceBookingRepository(ApplicationDbContext context) => _context = context;

        public Task<FinanceBookingInfo?> GetInfoAsync(int bookingId) =>
            _context.Bookings
                .AsNoTracking()
                .Where(b => b.Id == bookingId)
                .Select(b => new FinanceBookingInfo
                {
                    Id = b.Id,
                    GuestId = b.GuestId,
                    HostId = b.Listing.RentalUnit.Property.HostId,
                    RentalAmount = b.RentalAmount,
                    InitialInstallmentAmount = b.Installments.OrderBy(i => i.Number)
                        .Select(i => (decimal?)i.Amount).FirstOrDefault(),
                    SecurityDepositAmount = b.SecurityDepositAmount,
                    TotalAmount = b.TotalAmount,
                    CommissionRate = b.CommissionRate,
                    Currency = b.Currency,
                    CheckIn = b.CheckIn,
                    IssueWindowEndsAt = b.IssueWindowEndsAt,
                    Status = b.Status
                })
                .FirstOrDefaultAsync();
    }
}
