using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class PaymentService : IPaymentService
    {
        private readonly IFinanceBookingRepository _bookings;
        private readonly IPaymentMethodRepo _methods;
        private readonly IPaymentAuthorizationRepository _auth;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IHostPayoutRepository _payouts;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IBookingInstallmentRepository _installments;
        private readonly ITransactionManager _transactionManager;
        private readonly IOptions<PlatformOptions> _options;

        public PaymentService(IFinanceBookingRepository bookings, IPaymentMethodRepo methods,
            IPaymentAuthorizationRepository auth, ISecurityDepositRepository deposits,
            IHostPayoutRepository payouts, IFinancialTransactionRepository txs,
            IBookingInstallmentRepository installments, ITransactionManager transactionManager,
            IOptions<PlatformOptions> options)
        {
            _bookings = bookings; _methods = methods; _auth = auth; _deposits = deposits;
            _payouts = payouts; _txs = txs; _installments = installments;
            _transactionManager = transactionManager; _options = options;
        }

        public (bool Success, string Message) Authorize(int bookingId, int paymentMethodId) =>
            AuthorizeAsync(bookingId, paymentMethodId).GetAwaiter().GetResult();
        public (bool Success, string Message) CaptureRental(int bookingId) =>
            CaptureAsync(bookingId).GetAwaiter().GetResult();
        public (bool Success, string Message) ReleaseAuthorization(int bookingId) =>
            ReleaseAuthAsync(bookingId).GetAwaiter().GetResult();
        public (bool Success, string Message) RefundForCancellation(int bookingId, decimal refundPercentage) =>
            RefundAsync(bookingId, refundPercentage).GetAwaiter().GetResult();

        private static FinancialTransaction NewTx(TransactionType type, decimal amount, string currency,
            string key, string reason, int bookingId, DateTime now) => new()
            {
                TransactionType = type,
                Amount = amount,
                Currency = currency,
                Status = TransactionStatus.Completed,
                IdempotencyKey = key,
                Reason = reason,
                CreatedAt = now,
                CompletedAt = now,
                BookingId = bookingId
            };

        // ---------- Authorize: reserves the full simulated booking amount from the available balance ----------
        private async Task<(bool, string)> AuthorizeAsync(int bookingId, int paymentMethodId)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var existingAuthorization = await _auth.GetByBookingIdAsync(bookingId);
            if (existingAuthorization is not null)
                return existingAuthorization.Status == PaymentAuthorizationStatus.Released
                    ? (false, "The payment authorization for this booking was already released.")
                    : (true, "Payment was already authorized.");

            var method = _methods.GetById(paymentMethodId);
            if (!method.Success || method.Data is null
                || method.Data.UserId != info.GuestId || !method.Data.IsActive)
                return (false, "The selected payment method is not available.");

            var now = DateTime.UtcNow;
            if (method.Data.ExpiryYear is int y && method.Data.ExpiryMonth is int m
                && (y < now.Year || (y == now.Year && m < now.Month)))
                return (false, "The selected card has expired.");

            var amountToAuthorize = (info.InitialInstallmentAmount ?? info.RentalAmount) + info.SecurityDepositAmount;
            if (method.Data.Balance < amountToAuthorize)
                return (false, "Payment failed: the selected method must cover the first rental installment and full security deposit.");

            using var transaction = _transactionManager.Begin();
            var reserved = _methods.AdjustBalance(paymentMethodId, -amountToAuthorize);
            if (!reserved.Success)
                return (false, "Payment failed: the available balance changed or is insufficient. Please try again.");

            var auth = new PaymentAuthorization
            {
                BookingId = bookingId,
                PaymentMethodId = paymentMethodId,
                Amount = amountToAuthorize,
                Currency = info.Currency,
                Status = PaymentAuthorizationStatus.Authorized,
                IdempotencyKey = $"booking:{bookingId}:authorization",
                AuthorizedAt = now
            };
            await _auth.AddAsync(auth);

            if (info.SecurityDepositAmount > 0)
            {
                await _deposits.AddAsync(new SecurityDeposit
                {
                    BookingId = bookingId,
                    Amount = info.SecurityDepositAmount,
                    CapturedAmount = 0,
                    Status = SecurityDepositStatus.Authorized,
                    AuthorizedAt = now
                });
            }

            var tx = NewTx(TransactionType.Authorization, amountToAuthorize, info.Currency,
                $"booking:{bookingId}:authorization", "Booking authorization", bookingId, now);
            tx.PaymentAuthorization = auth;
            await _txs.AddAsync(tx);

            await _txs.SaveChangesAsync();
            transaction.Commit();
            return (true, "Payment authorized.");
        }

        // ---------- CaptureRental: finalize the rental portion of the existing reservation and create escrow ----------
        private async Task<(bool, string)> CaptureAsync(int bookingId)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");
            if (auth.Status == PaymentAuthorizationStatus.Released)
                return (false, "The authorization was already released.");

            var installments = await _installments.GetByBookingIdAsync(bookingId);
            var firstInstallment = installments.FirstOrDefault();
            var captureAmount = firstInstallment?.Amount ?? info.RentalAmount;
            var key = firstInstallment == null
                ? $"booking:{bookingId}:capture"
                : $"booking:{bookingId}:installment:{firstInstallment.Number}:capture";
            if (await _txs.GetByIdempotencyKeyAsync(key) is not null)
                return (true, "Rental installment was already captured.");

            using var transaction = _transactionManager.Begin();
            var now = DateTime.UtcNow;
            var tx = NewTx(TransactionType.Capture, captureAmount, auth.Currency, key,
                firstInstallment == null ? "Rental captured" : "First monthly rental installment captured", bookingId, now);
            tx.PaymentAuthorizationId = auth.Id;
            await _txs.AddAsync(tx);

            auth.Status = info.SecurityDepositAmount > 0
                ? PaymentAuthorizationStatus.PartiallyCaptured
                : PaymentAuthorizationStatus.Captured;

            var commission = MoneyMath.Percent(captureAmount, info.CommissionRate);
            var payout = await _payouts.GetByBookingAndTypeAsync(bookingId, PayoutType.RentalRelease);
            if (payout is null)
            {
                payout = new HostPayout
                {
                    BookingId = bookingId,
                    HostId = info.HostId,
                    PayoutType = PayoutType.RentalRelease,
                    GrossAmount = captureAmount,
                    CommissionAmount = commission,
                    PenaltyDeductionAmount = 0,
                    NetAmount = captureAmount - commission,
                    Currency = info.Currency,
                    Status = PayoutStatus.Pending,
                    ScheduledAt = info.IssueWindowEndsAt ?? info.CheckIn.AddHours(_options.Value.IssueWindowHours)
                };
                await _payouts.AddAsync(payout);
            }

            if (firstInstallment != null)
            {
                firstInstallment.Status = Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Paid;
                firstInstallment.PaidAt = now;
                firstInstallment.HostPayout = payout;
                firstInstallment.GraceEndsAt = null;
            }

            await _txs.SaveChangesAsync();
            transaction.Commit();
            return (true, "Rental captured.");
        }

        // ---------- ReleaseAuthorization: reject / expire (nothing was captured) ----------
        private async Task<(bool, string)> ReleaseAuthAsync(int bookingId)
        {
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (true, "Nothing to release.");
            if (auth.Status == PaymentAuthorizationStatus.Released) return (true, "Already released.");
            var installments = await _installments.GetByBookingIdAsync(bookingId);
            var firstCaptureKey = installments.Count == 0
                ? $"booking:{bookingId}:capture"
                : $"booking:{bookingId}:installment:{installments[0].Number}:capture";
            if (await _txs.GetByIdempotencyKeyAsync(firstCaptureKey) is not null)
                return (false, "The rental was already captured; use a refund instead.");

            using var transaction = _transactionManager.Begin();
            var now = DateTime.UtcNow;
            var restored = _methods.AdjustBalance(auth.PaymentMethodId, auth.Amount);
            if (!restored.Success)
                return (false, "Could not return the authorized funds: " + restored.Message);

            var tx = NewTx(TransactionType.AuthorizationRelease, auth.Amount, auth.Currency,
                $"booking:{bookingId}:authorization-release", "Authorization released", bookingId, now);
            tx.PaymentAuthorizationId = auth.Id;
            await _txs.AddAsync(tx);
            auth.Status = PaymentAuthorizationStatus.Released;
            foreach (var installment in installments.Where(x => x.Status is Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Pending or Sakan.DAL.Enums.Booking.BookingInstallmentStatus.PastDue))
                installment.Status = Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Cancelled;

            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            if (deposit is not null && deposit.Status != SecurityDepositStatus.Released)
            {
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
            }

            await _txs.SaveChangesAsync();
            transaction.Commit();
            return (true, "Authorization released.");
        }

        // ---------- RefundForCancellation: refund % of rental, rest goes to host, deposit fully released ----------
        private async Task<(bool, string)> RefundAsync(int bookingId, decimal refundPercentage)
        {
            if (refundPercentage < 0 || refundPercentage > 100)
                return (false, "Refund percentage must be between 0 and 100.");

            var refundKey = $"booking:{bookingId}:refund:cancel";
            if (await _txs.GetByIdempotencyKeyAsync(refundKey) is not null)
                return (true, "Cancellation refund was already applied.");

            var installments = await _installments.GetByBookingIdAsync(bookingId);
            var firstCaptureKey = installments.Count == 0
                ? $"booking:{bookingId}:capture"
                : $"booking:{bookingId}:installment:{installments[0].Number}:capture";
            if (await _txs.GetByIdempotencyKeyAsync(firstCaptureKey) is null)
                return await ReleaseAuthAsync(bookingId);

            if (installments.Count > 0)
                return await RefundInstallmentPlanAsync(bookingId, refundPercentage, refundKey, installments);

            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");
            var payout = await _payouts.GetByBookingAndTypeAsync(bookingId, PayoutType.RentalRelease);
            if (payout is null) return (false, "No rental payout found for this booking.");
            if (payout.Status != PayoutStatus.Pending)
                return (false, $"The rental payout is {payout.Status}; it can no longer be refunded.");

            using var transaction = _transactionManager.Begin();
            var now = DateTime.UtcNow;
            var refund = MoneyMath.Round(info.RentalAmount * refundPercentage / 100m);

            if (refund > 0)
            {
                var tx = NewTx(TransactionType.Refund, refund, auth.Currency, refundKey,
                    $"Cancellation refund ({refundPercentage:0.##}%)", bookingId, now);
                tx.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(tx);
            }

            // What the host keeps (commission only on that part)
            var gross = info.RentalAmount - refund;
            var commission = MoneyMath.Percent(gross, info.CommissionRate);
            payout.GrossAmount = gross;
            payout.CommissionAmount = commission;
            payout.PenaltyDeductionAmount = 0;
            payout.NetAmount = gross - commission;
            payout.Status = gross > 0 ? PayoutStatus.Pending : PayoutStatus.Cancelled;

            // Deposit is always released in full on cancellation
            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            var depositRefund = 0m;
            if (deposit is not null && deposit.Status == SecurityDepositStatus.Authorized && deposit.Amount > 0)
            {
                var rel = NewTx(TransactionType.SecurityRelease, deposit.Amount, auth.Currency,
                    $"booking:{bookingId}:security-release", "Deposit released on cancellation", bookingId, now);
                rel.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(rel);
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
                depositRefund = deposit.Amount;
            }

            var returned = _methods.AdjustBalance(auth.PaymentMethodId, refund + depositRefund);
            if (!returned.Success)
                return (false, "Could not return the refunded funds: " + returned.Message);

            await _txs.SaveChangesAsync();
            transaction.Commit();
            return (true, "Cancellation refund applied.");
        }

        private async Task<(bool Success, string Message)> RefundInstallmentPlanAsync(
            int bookingId, decimal refundPercentage, string refundKey, List<BookingInstallment> installments)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return (false, "Booking not found.");
            var auth = await _auth.GetByBookingIdAsync(bookingId);
            if (auth is null) return (false, "No payment authorization found for this booking.");

            var paid = installments.Where(x => x.Status == Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Paid).ToList();
            if (paid.Count == 0)
                return await ReleaseAuthAsync(bookingId);

            var refunds = new Dictionary<int, decimal>();
            var paidRentalTotal = paid.Sum(x => x.Amount);
            var totalRefund = MoneyMath.Round(paidRentalTotal * refundPercentage / 100m);
            var allocatedRefund = 0m;
            for (var index = 0; index < paid.Count; index++)
            {
                var installment = paid[index];
                if (!installment.HostPayoutId.HasValue)
                    return (false, $"The escrow payout for installment {installment.Number} was not found.");
                var payout = await _payouts.GetByIdAsync(installment.HostPayoutId.Value);
                if (payout is null || payout.Status != PayoutStatus.Pending)
                    return (false, "A paid installment payout can no longer be refunded.");

                var refund = index == paid.Count - 1
                    ? totalRefund - allocatedRefund
                    : decimal.Floor(totalRefund * installment.Amount / paidRentalTotal * 100m) / 100m;
                refunds[installment.Id] = refund;
                allocatedRefund += refund;
            }

            using var transaction = _transactionManager.Begin();
            var now = DateTime.UtcNow;
            if (totalRefund > 0)
            {
                var tx = NewTx(TransactionType.Refund, totalRefund, auth.Currency, refundKey,
                    $"Cancellation refund ({refundPercentage:0.##}% of paid installments)", bookingId, now);
                tx.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(tx);
            }

            foreach (var installment in paid)
            {
                var payout = await _payouts.GetByIdAsync(installment.HostPayoutId!.Value);
                var gross = installment.Amount - refunds[installment.Id];
                var commission = MoneyMath.Percent(gross, info.CommissionRate);
                payout!.GrossAmount = gross;
                payout.CommissionAmount = commission;
                payout.PenaltyDeductionAmount = 0;
                payout.NetAmount = gross - commission;
                payout.Status = gross > 0 ? PayoutStatus.Pending : PayoutStatus.Cancelled;
            }

            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            var depositRefund = 0m;
            if (deposit is not null && deposit.Status == SecurityDepositStatus.Authorized && deposit.Amount > 0)
            {
                var release = NewTx(TransactionType.SecurityRelease, deposit.Amount, auth.Currency,
                    $"booking:{bookingId}:security-release", "Deposit released on cancellation", bookingId, now);
                release.PaymentAuthorizationId = auth.Id;
                await _txs.AddAsync(release);
                deposit.Status = SecurityDepositStatus.Released;
                deposit.ReleasedAt = now;
                depositRefund = deposit.Amount;
            }

            var returned = _methods.AdjustBalance(auth.PaymentMethodId, totalRefund + depositRefund);
            if (!returned.Success)
                return (false, "Could not return the refunded funds: " + returned.Message);

            foreach (var installment in installments.Where(x => x.Status is Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Pending or Sakan.DAL.Enums.Booking.BookingInstallmentStatus.PastDue))
                installment.Status = Sakan.DAL.Enums.Booking.BookingInstallmentStatus.Cancelled;

            await _txs.SaveChangesAsync();
            transaction.Commit();
            return (true, "Cancellation refund applied to the rent paid; remaining installments cancelled and deposit released.");
        }
    }
}