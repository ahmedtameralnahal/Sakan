using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Dispute;   // adjust to M5's namespace
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class DisputeResolutionReadRepository : IDisputeResolutionReadRepository
    {
        private readonly ApplicationDbContext _context;
        public DisputeResolutionReadRepository(ApplicationDbContext context) => _context = context;

        public Task<ResolutionInfo?> GetInfoAsync(int resolutionId) =>
            _context.Set<DisputeResolution>()
                .AsNoTracking()
                .Where(r => r.Id == resolutionId)
                .Select(r => new ResolutionInfo
                {
                    ResolutionId = r.Id,
                    BookingId = r.Dispute.BookingId,
                    IsDamageClaim = r.Dispute.DisputeType == DisputeType.DamageClaim,
                    GuestRefundAmount = r.GuestRefundAmount,
                    HostReleaseAmount = r.HostReleaseAmount,
                    DepositCapturedAmount = r.DepositCapturedAmount,
                    ClaimedAmount = r.Dispute.ClaimedAmount ?? 0m,
                    RentalAmount = r.Dispute.Booking.Installments.Any()
                        ? r.Dispute.Booking.Installments
                            .Where(i => i.Status == Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Paid)
                            .Sum(i => (decimal?)i.Amount) ?? 0m
                        : r.Dispute.Booking.RentalAmount,
                    CommissionRate = r.Dispute.Booking.CommissionRate
                })
                .FirstOrDefaultAsync();

        public Task<bool> HasOpenDisputeAsync(int bookingId) =>
            _context.Set<Dispute>().AnyAsync(d => d.BookingId == bookingId
                && (d.Status == DisputeStatus.Open || d.Status == DisputeStatus.UnderReview));

        public Task<bool> HasDepositBlockingDisputeAsync(int bookingId) =>
            _context.Set<Dispute>().AnyAsync(d => d.BookingId == bookingId
                && (d.Status == DisputeStatus.UnderReview
                    || (d.DisputeType == DisputeType.DamageClaim && d.Status == DisputeStatus.Open)));
    }
}