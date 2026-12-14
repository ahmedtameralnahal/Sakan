using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Finance;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostEarningsService : IHostEarningsService
    {
        private readonly IHostPayoutRepository _payouts;
        private readonly IHostPenaltyRepository _penalties;

        public HostEarningsService(IHostPayoutRepository payouts, IHostPenaltyRepository penalties)
        {
            _payouts = payouts; _penalties = penalties;
        }

        public async Task<HostEarningsVM> GetAsync(string hostId)
        {
            var payouts = await _payouts.GetByHostIdAsync(hostId);
            var openPenalties = await _penalties.GetOpenByHostIdAsync(hostId);

            var cairoNow = DateTime.UtcNow.ToCairo();
            var monthStartUtc = FinanceHelpers.CairoStartToUtc(new DateTime(cairoNow.Year, cairoNow.Month, 1))!.Value;

            var upcoming = payouts
                .Where(p => p.Status == PayoutStatus.Pending || p.Status == PayoutStatus.OnHold)
                .Sum(p => p.NetAmount);
            var openTotal = openPenalties.Sum(p => p.RemainingAmount);

            return new HostEarningsVM
            {
                Currency = payouts.FirstOrDefault()?.Currency ?? "EGP",
                UpcomingNet = upcoming,
                // penalties are taken from upcoming payouts, oldest first
                UpcomingAfterPenalties = Math.Max(0m, upcoming - openTotal),
                PaidTotal = payouts.Where(p => p.Status == PayoutStatus.Paid).Sum(p => p.NetAmount),
                ThisMonthPaid = payouts
                    .Where(p => p.Status == PayoutStatus.Paid && p.PaidAt >= monthStartUtc)
                    .Sum(p => p.NetAmount),
                OpenPenaltiesTotal = openTotal,
                OpenPenalties = openPenalties.Select(p => new HostPenaltyItemVM
                {
                    BookingId = p.CancelledBookingId,
                    Amount = p.Amount,
                    RemainingAmount = p.RemainingAmount,
                    CreatedAtUtc = p.CreatedAt
                }).ToList(),
                Payouts = payouts.Take(100).Select(FinanceHelpers.ToRow).ToList()
            };
        }
    }
}