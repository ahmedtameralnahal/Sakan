using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ResolutionFinanceService : IResolutionFinanceService
    {
        private readonly IDisputeResolutionReadRepository _resolutions;
        private readonly IPaymentAuthorizationRepository _auth;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IHostPayoutRepository _payouts;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IPaymentMethodRepo _methods;
        private readonly ITransactionManager _transactions;

        public ResolutionFinanceService(IDisputeResolutionReadRepository resolutions, IPaymentAuthorizationRepository auth,
            ISecurityDepositRepository deposits, IHostPayoutRepository payouts, IFinancialTransactionRepository txs,
            IPaymentMethodRepo methods, ITransactionManager transactions)
        {
            _resolutions = resolutions; _auth = auth; _deposits = deposits; _payouts = payouts;
            _txs = txs; _methods = methods; _transactions = transactions;
        }

        // The contract is synchronous; ASP.NET Core has no sync context so this is safe.
        public (bool Success, string Message) ApplyResolution(int disputeResolutionId, string adminId) =>
            ApplyAsync(disputeResolutionId, adminId).GetAwaiter().GetResult();

        private async Task<(bool Success, string Message)> ApplyAsync(int resolutionId, string adminId)
        {
            try
            {
                var info = await _resolutions.GetInfoAsync(resolutionId);
                if (info is null) return (false, "Dispute resolution not found.");
                if (info.GuestRefundAmount < 0 || info.HostReleaseAmount < 0 || info.DepositCapturedAmount < 0)
                    return (false, "Resolution amounts cannot be negative.");

                using var transaction = _transactions.Begin();
                var result = info.IsDamageClaim
                    ? await ApplyDamageClaimAsync(info, adminId)
                    : await ApplyCheckInIssueAsync(info, adminId);

                if (result.Success)
                    transaction.Commit();
                else
                    transaction.Rollback();

                return result;
            }
            catch (Exception ex)
            {
                return (false, "The financial step failed, you can retry: " + ex.GetBaseException().Message);
            }
        }

        private static string Key(string kind, ResolutionInfo i) => $"dispute:{kind}:{i.BookingId}:{i.ResolutionId}";

        // ---------- CheckInIssue: refund the guest + release the rest to the host ----------
        private async Task<(bool Success, string Message)> ApplyCheckInIssueAsync(ResolutionInfo info, string adminId)
        {
            if (info.GuestRefundAmount + info.HostReleaseAmount != info.RentalAmount)
                return (false, "Guest refund + host release must equal the rental amount.");

            var auth = await _auth.GetByBookingIdAsync(info.BookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");
            var refundKey = Key("refund", info);
            if (info.GuestRefundAmount > 0 && await _txs.GetByIdempotencyKeyAsync(refundKey) is not null)
                return (true, "Financial resolution was already applied.");
            if (info.RentalAmount <= 0)
                return (false, "There is no paid rent available for this check-in resolution.");

            var payouts = await _payouts.GetRentalPayoutsByBookingIdAsync(info.BookingId);
            if (payouts.Count == 0) return (false, "No rental payout found for this booking.");
            if (payouts.Any(p => p.Status != PayoutStatus.Pending && p.Status != PayoutStatus.OnHold))
                return (false, "At least one rental payout is no longer available for dispute settlement.");
            if (payouts.Sum(p => p.GrossAmount) != info.RentalAmount)
                return (false, "The rental payouts do not match rent actually paid for this booking.");

            var now = DateTime.UtcNow;

            if (info.GuestRefundAmount > 0)
            {
                if (await _txs.GetByIdempotencyKeyAsync(refundKey) is null)
                {
                    await _txs.AddAsync(new FinancialTransaction
                    {
                        TransactionType = TransactionType.Refund,
                        Amount = info.GuestRefundAmount,
                        Currency = auth.Currency,
                        Status = TransactionStatus.Completed,
                        IdempotencyKey = refundKey,
                        Reason = $"Dispute resolution #{info.ResolutionId}",
                        CreatedAt = now,
                        CompletedAt = now,
                        BookingId = info.BookingId,
                        PaymentAuthorizationId = auth.Id,
                        DisputeResolutionId = info.ResolutionId,
                        InitiatedById = adminId
                    });

                    var returned = _methods.AdjustBalance(auth.PaymentMethodId, info.GuestRefundAmount);
                    if (!returned.Success)
                        return (false, "Could not return the guest refund: " + returned.Message);
                }
            }

            var allocatedHostRelease = 0m;
            for (var index = 0; index < payouts.Count; index++)
            {
                var payout = payouts[index];
                var gross = index == payouts.Count - 1
                    ? info.HostReleaseAmount - allocatedHostRelease
                    : decimal.Floor(info.HostReleaseAmount * payout.GrossAmount / info.RentalAmount * 100m) / 100m;
                allocatedHostRelease += gross;
                var commission = FinanceHelpers.Round(gross * info.CommissionRate);
                payout.GrossAmount = gross;
                payout.CommissionAmount = commission;
                payout.PenaltyDeductionAmount = 0;
                payout.NetAmount = gross - commission;
                payout.Status = gross > 0 ? PayoutStatus.Pending : PayoutStatus.Cancelled;
            }

            await _txs.SaveChangesAsync();   // one save = one DB transaction
            return (true, "Financial resolution applied.");
        }

        // ---------- DamageClaim: capture from the deposit, pay the host, release the remainder ----------
        private async Task<(bool Success, string Message)> ApplyDamageClaimAsync(ResolutionInfo info, string adminId)
        {
            var deposit = await _deposits.GetByBookingIdAsync(info.BookingId);
            if (deposit is null) return (false, "No security deposit found for this booking.");
            var auth = await _auth.GetByBookingIdAsync(info.BookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");

            var now = DateTime.UtcNow;
            var amount = info.DepositCapturedAmount;
            var captureKey = Key("seccapture", info);

            if (amount > info.ClaimedAmount)
                return (false, "The captured amount cannot exceed the host's damage claim.");

            if (amount > 0 && await _txs.GetByIdempotencyKeyAsync(captureKey) is null)
            {
                if (deposit.Status == SecurityDepositStatus.Released)
                    return (false, "The deposit was already released.");
                if (amount > deposit.Amount - deposit.CapturedAmount)
                    return (false, "The captured amount cannot exceed the remaining deposit (deposit - already captured).");

                var rental = await _payouts.GetByBookingAndTypeAsync(info.BookingId, PayoutType.RentalRelease);
                if (rental is null) return (false, "No rental payout found, so the host cannot be identified.");
                if (await _payouts.GetByBookingAndTypeAsync(info.BookingId, PayoutType.DamageCompensation) is not null)
                    return (false, "A damage compensation payout already exists for this booking.");

                deposit.CapturedAmount += amount;

                // No commission, paid immediately
                var compensation = new HostPayout
                {
                    PayoutType = PayoutType.DamageCompensation,
                    GrossAmount = amount,
                    CommissionAmount = 0,
                    PenaltyDeductionAmount = 0,
                    NetAmount = amount,
                    Currency = auth.Currency,
                    Status = PayoutStatus.Paid,
                    ScheduledAt = now,
                    PaidAt = now,
                    BookingId = info.BookingId,
                    HostId = rental.HostId
                };
                await _payouts.AddAsync(compensation);

                await _txs.AddAsync(new FinancialTransaction
                {
                    TransactionType = TransactionType.SecurityCapture,
                    Amount = amount,
                    Currency = auth.Currency,
                    Status = TransactionStatus.Completed,
                    IdempotencyKey = captureKey,
                    Reason = $"Damage claim, dispute resolution #{info.ResolutionId}",
                    CreatedAt = now,
                    CompletedAt = now,
                    BookingId = info.BookingId,
                    PaymentAuthorizationId = auth.Id,
                    DisputeResolutionId = info.ResolutionId,
                    InitiatedById = adminId
                });

                await _txs.AddAsync(new FinancialTransaction
                {
                    TransactionType = TransactionType.Payout,
                    Amount = amount,
                    Currency = auth.Currency,
                    Status = TransactionStatus.Completed,
                    IdempotencyKey = Key("dmgpayout", info),
                    Reason = $"Damage compensation, dispute resolution #{info.ResolutionId}",
                    CreatedAt = now,
                    CompletedAt = now,
                    BookingId = info.BookingId,
                    HostPayout = compensation,
                    DisputeResolutionId = info.ResolutionId,
                    InitiatedById = adminId
                });
            }

            // Release whatever is left of the deposit (the whole deposit when the claim is rejected)
            var remainder = deposit.Amount - deposit.CapturedAmount;
            var releaseKey = Key("secrelease", info);
            if (deposit.Status != SecurityDepositStatus.Released && remainder > 0
                && await _txs.GetByIdempotencyKeyAsync(releaseKey) is null)
            {
                var returned = _methods.AdjustBalance(auth.PaymentMethodId, remainder);
                if (!returned.Success)
                    return (false, "Could not return the remaining deposit: " + returned.Message);

                await _txs.AddAsync(new FinancialTransaction
                {
                    TransactionType = TransactionType.SecurityRelease,
                    Amount = remainder,
                    Currency = auth.Currency,
                    Status = TransactionStatus.Completed,
                    IdempotencyKey = releaseKey,
                    Reason = $"Deposit remainder, dispute resolution #{info.ResolutionId}",
                    CreatedAt = now,
                    CompletedAt = now,
                    BookingId = info.BookingId,
                    PaymentAuthorizationId = auth.Id,
                    DisputeResolutionId = info.ResolutionId,
                    InitiatedById = adminId
                });
                deposit.ReleasedAt = now;
            }

            if (deposit.Status != SecurityDepositStatus.Released || deposit.CapturedAmount > 0)
            {
                deposit.Status = deposit.CapturedAmount <= 0 ? SecurityDepositStatus.Released
                    : deposit.CapturedAmount >= deposit.Amount ? SecurityDepositStatus.Captured
                    : SecurityDepositStatus.PartiallyCaptured;
            }

            await _txs.SaveChangesAsync();   // everything above commits together or not at all
            return (true, "Financial resolution applied.");
        }
    }
}
