using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Finance;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PayoutService : IPayoutService
    {
        private readonly IHostPayoutRepository _payouts;
        private readonly IHostPenaltyRepository _penalties;
        private readonly IHostPenaltyDeductionRepository _deductions;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IAuditService _audit;

        public PayoutService(IHostPayoutRepository payouts, IHostPenaltyRepository penalties,
            IHostPenaltyDeductionRepository deductions, IFinancialTransactionRepository txs,
            IDisputeResolutionReadRepository disputes, IAuditService audit)
        {
            _payouts = payouts; _penalties = penalties; _deductions = deductions;
            _txs = txs; _disputes = disputes; _audit = audit;
        }

        public async Task<PayoutIndexVM> GetIndexAsync(string? status, string? type, string? hostQuery, int page)
        {
            page = FinanceHelpers.NormalizePage(page);
            var paging = new PagingInfo { Page = page };
            var (items, total) = await _payouts.GetPagedAsync(
                FinanceHelpers.ParseEnum<PayoutStatus>(status),
                FinanceHelpers.ParseEnum<PayoutType>(type),
                hostQuery, page, paging.PageSize);
            paging.TotalCount = total;

            return new PayoutIndexVM
            {
                Items = items.Select(FinanceHelpers.ToRow).ToList(),
                Paging = paging,
                Status = status,
                Type = type,
                HostQuery = hostQuery
            };
        }

        public async Task<PayoutDetailsVM?> GetDetailsAsync(int id)
        {
            var payout = await _payouts.GetDetailsAsync(id);
            if (payout is null) return null;

            var hasDispute = await _disputes.HasOpenDisputeAsync(payout.BookingId);
            var blocker = ReleaseBlocker(payout, hasDispute, DateTime.UtcNow);

            return new PayoutDetailsVM
            {
                Payout = FinanceHelpers.ToRow(payout),
                Transactions = payout.Transactions.OrderBy(t => t.CreatedAt).Select(FinanceHelpers.ToRow).ToList(),
                Deductions = payout.PenaltyDeductions
                    .Select(d => new PayoutDeductionVM { PenaltyId = d.HostPenaltyId, Amount = d.Amount }).ToList(),
                CanRelease = blocker is null,
                ReleaseBlockedReason = blocker
            };
        }

        public async Task<(bool Success, string Message)> ReleaseAsync(int id, string? adminId)
        {
            try
            {
                var payout = await _payouts.GetByIdAsync(id);
                if (payout is null) return (false, "Payout not found.");
                if (payout.Status == PayoutStatus.Paid) return (true, "This payout was already released.");


                var hasDispute = await _disputes.HasOpenDisputeAsync(payout.BookingId);
                var blocker = ReleaseBlocker(payout, hasDispute, DateTime.UtcNow);
                if (blocker is not null) return (false, blocker);

                // Deduct the host's open penalties, oldest first, never more than Gross - Commission
                var now = DateTime.UtcNow;
                var cap = payout.GrossAmount - payout.CommissionAmount;
                var remaining = cap;
                decimal totalDeduction = 0;

                var penalties = await _penalties.GetOpenByHostIdAsync(payout.HostId);
                foreach (var penalty in penalties)
                {
                    if (remaining <= 0) break;
                    var amount = Math.Min(penalty.RemainingAmount, remaining);
                    if (amount <= 0) continue;

                    penalty.RemainingAmount -= amount;
                    if (penalty.RemainingAmount == 0) penalty.Status = HostPenaltyStatus.Settled;

                    await _deductions.AddAsync(new HostPenaltyDeduction
                    {
                        Amount = amount,
                        HostPenaltyId = penalty.Id,
                        HostPayoutId = payout.Id
                    });
                    remaining -= amount;
                    totalDeduction += amount;
                }

                payout.PenaltyDeductionAmount = totalDeduction;
                payout.NetAmount = cap - totalDeduction;
                payout.Status = PayoutStatus.Paid;
                payout.PaidAt = now;

                if (payout.NetAmount > 0)
                    await AddTx(payout, TransactionType.Payout, payout.NetAmount, "net", adminId, now);
                if (payout.CommissionAmount > 0)
                    await AddTx(payout, TransactionType.PlatformFee, payout.CommissionAmount, "fee", adminId, now);
                if (totalDeduction > 0)
                    await AddTx(payout, TransactionType.PenaltyDeduction, totalDeduction, "penalty", adminId, now);

                await _payouts.SaveChangesAsync();

                if (adminId is not null)
                    _audit.Log(adminId, "ReleasePayout", nameof(HostPayout), payout.Id.ToString(),
                        $"Net {payout.NetAmount:0.00}, commission {payout.CommissionAmount:0.00}, penalties {totalDeduction:0.00}");

                return (true, $"Payout released. Net amount: {payout.NetAmount.ToMoney(payout.Currency)}.");
            }
            catch (DbUpdateException)
            {
                return (false, "The payout was changed by another request. Refresh the page and try again.");
            }
            catch (Exception ex)
            {
                return (false, "Could not release the payout: " + ex.GetBaseException().Message);
            }
        }

        private Task AddTx(HostPayout payout, TransactionType type, decimal amount, string suffix, string? adminId, DateTime now) =>
            _txs.AddAsync(new FinancialTransaction
            {
                TransactionType = type,
                Amount = amount,
                Currency = payout.Currency,
                Status = TransactionStatus.Completed,
                IdempotencyKey = $"payout:{payout.Id}:{suffix}",
                Reason = adminId is null ? "Automatic payout release" : "Manual payout release",
                CreatedAt = now,
                CompletedAt = now,
                BookingId = payout.BookingId,
                HostPayoutId = payout.Id,
                InitiatedById = adminId
            });

        // null = release allowed
        private static string? ReleaseBlocker(HostPayout p, bool hasOpenDispute, DateTime now)
        {
            if (p.PayoutType != PayoutType.RentalRelease && p.PayoutType != PayoutType.RentalInstallment)
                return "Only rental payouts can be released manually.";
            if (p.Status != PayoutStatus.Pending) return $"The payout is {p.Status}; only Pending payouts can be released.";
            if (p.ScheduledAt is null || p.ScheduledAt > now) return "The payout is not due yet.";
            if (hasOpenDispute) return "The booking has a dispute that is still Open or Under review.";
            return null;
        }
    }
}