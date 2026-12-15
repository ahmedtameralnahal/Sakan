using Microsoft.Extensions.Options;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingInstallmentService : IBookingInstallmentService
    {
        private const decimal DefaultDepositPenaltyRate = 0.10m;
        private readonly IBookingInstallmentRepository _installments;
        private readonly IBookingRepository _bookings;
        private readonly IPaymentAuthorizationRepository _authorizations;
        private readonly IPaymentMethodRepo _paymentMethods;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IHostPayoutRepository _payouts;
        private readonly IFinancialTransactionRepository _transactions;
        private readonly ITransactionManager _transactionManager;
        private readonly BookingStateMachine _stateMachine;
        private readonly IOptions<PlatformOptions> _options;

        public BookingInstallmentService(
            IBookingInstallmentRepository installments,
            IBookingRepository bookings,
            IPaymentAuthorizationRepository authorizations,
            IPaymentMethodRepo paymentMethods,
            ISecurityDepositRepository deposits,
            IHostPayoutRepository payouts,
            IFinancialTransactionRepository transactions,
            ITransactionManager transactionManager,
            BookingStateMachine stateMachine,
            IOptions<PlatformOptions> options)
        {
            _installments = installments;
            _bookings = bookings;
            _authorizations = authorizations;
            _paymentMethods = paymentMethods;
            _deposits = deposits;
            _payouts = payouts;
            _transactions = transactions;
            _transactionManager = transactionManager;
            _stateMachine = stateMachine;
            _options = options;
        }

        public async Task<(bool Success, string Message)> ProcessDueInstallmentsAsync()
        {
            var ids = await _installments.GetDueIdsAsync(DateTime.UtcNow);
            var paid = 0;
            var pastDue = 0;
            var cancelled = 0;
            var failed = new List<string>();

            foreach (var id in ids)
            {
                _installments.ClearTracking();
                using var tx = _transactionManager.Begin();
                try
                {
                    await _installments.LockAsync(id);
                    var installment = await _installments.GetByIdAsync(id);
                    if (installment == null || installment.Status is BookingInstallmentStatus.Paid or BookingInstallmentStatus.Cancelled
                        || installment.Booking.Status != BookingStatus.Confirmed)
                    {
                        tx.Rollback();
                        continue;
                    }

                    var authorization = await _authorizations.GetByBookingIdAsync(installment.BookingId);
                    if (authorization == null)
                    {
                        tx.Rollback();
                        failed.Add($"Installment #{id}: payment authorization not found.");
                        continue;
                    }

                    var now = DateTime.UtcNow;
                    if (installment.Status == BookingInstallmentStatus.PastDue
                        && installment.GraceEndsAt.HasValue && installment.GraceEndsAt.Value <= now)
                    {
                        var result = await CancelForNonPaymentAsync(installment, authorization, now);
                        if (!result.Success)
                        {
                            tx.Rollback();
                            failed.Add($"Installment #{id}: {result.Message}");
                            continue;
                        }

                        tx.Commit();
                        cancelled++;
                        continue;
                    }

                    var methodResult = _paymentMethods.GetById(authorization.PaymentMethodId);
                    var method = methodResult.Success ? methodResult.Data : null;
                    var cardExpired = method?.ExpiryYear is int year && method.ExpiryMonth is int month
                        && (year < now.Year || (year == now.Year && month < now.Month));
                    var paymentAvailable = method != null && method.IsActive && !cardExpired
                        && method.Balance >= installment.Amount;

                    if (paymentAvailable)
                    {
                        var debit = _paymentMethods.AdjustBalance(authorization.PaymentMethodId, -installment.Amount);
                        if (debit.Success)
                        {
                            await RecordInstallmentPaymentAsync(installment, authorization, now);
                            tx.Commit();
                            paid++;
                            continue;
                        }
                    }

                    if (installment.Status == BookingInstallmentStatus.Pending)
                    {
                        installment.Status = BookingInstallmentStatus.PastDue;
                        installment.GraceEndsAt = now.AddHours(48);
                    }

                    if (installment.GraceEndsAt.HasValue && installment.GraceEndsAt.Value <= now)
                    {
                        var result = await CancelForNonPaymentAsync(installment, authorization, now);
                        if (!result.Success)
                        {
                            tx.Rollback();
                            failed.Add($"Installment #{id}: {result.Message}");
                            continue;
                        }

                        tx.Commit();
                        cancelled++;
                    }
                    else
                    {
                        await _installments.SaveChangesAsync();
                        tx.Commit();
                        pastDue++;
                    }
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    failed.Add($"Installment #{id}: {ex.GetBaseException().Message}");
                }
            }

            var message = $"Paid {paid} installment(s), {pastDue} in grace period, cancelled {cancelled} booking(s), {failed.Count} failed.";
            if (failed.Count > 0)
                message += " Failures: " + string.Join(" | ", failed.Take(5));
            return (failed.Count == 0, message);
        }

        public async Task<(bool Success, string Message, InstallmentAlertVM? Data)> GetPastDueAlertAsync(string guestId)
        {
            if (string.IsNullOrWhiteSpace(guestId))
                return (false, "Guest id is required.", null);

            var installment = await _installments.GetPastDueForGuestAsync(guestId);
            if (installment == null)
                return (true, string.Empty, null);

            return (true, string.Empty, new InstallmentAlertVM
            {
                BookingId = installment.BookingId,
                InstallmentNumber = installment.Number,
                Amount = installment.Amount,
                Currency = installment.Booking.Currency,
                PaymentMethodId = installment.Booking.PaymentAuthorization?.PaymentMethodId,
                PaymentMethodTitle = installment.Booking.PaymentAuthorization?.PaymentMethod is { } method
                    ? $"{method.Brand} ending in {method.Last4}"
                    : null,
                GraceEndsAtUtc = installment.GraceEndsAt!.Value
            });
        }

        private async Task RecordInstallmentPaymentAsync(BookingInstallment installment,
            PaymentAuthorization authorization, DateTime now)
        {
            var booking = installment.Booking;
            var payout = new HostPayout
            {
                BookingId = booking.Id,
                HostId = booking.Listing.RentalUnit.Property.HostId,
                PayoutType = installment.Number == 1 ? PayoutType.RentalRelease : PayoutType.RentalInstallment,
                GrossAmount = installment.Amount,
                CommissionAmount = MoneyMath.Percent(installment.Amount, booking.CommissionRate),
                PenaltyDeductionAmount = 0,
                NetAmount = installment.Amount - MoneyMath.Percent(installment.Amount, booking.CommissionRate),
                Currency = booking.Currency,
                Status = PayoutStatus.Pending,
                ScheduledAt = installment.Number == 1
                    ? booking.IssueWindowEndsAt ?? booking.CheckIn.AddHours(_options.Value.IssueWindowHours)
                    : installment.DueAt.AddHours(_options.Value.IssueWindowHours)
            };
            await _payouts.AddAsync(payout);
            await _transactions.AddAsync(new FinancialTransaction
            {
                TransactionType = TransactionType.Capture,
                Amount = installment.Amount,
                Currency = authorization.Currency,
                Status = TransactionStatus.Completed,
                IdempotencyKey = $"booking:{booking.Id}:installment:{installment.Number}:capture",
                Reason = $"Rental installment {installment.Number} charged",
                CreatedAt = now,
                CompletedAt = now,
                BookingId = booking.Id,
                PaymentAuthorizationId = authorization.Id
            });

            installment.Status = BookingInstallmentStatus.Paid;
            installment.PaidAt = now;
            installment.GraceEndsAt = null;
            installment.HostPayout = payout;
            await _installments.SaveChangesAsync();
        }

        private async Task<(bool Success, string Message)> CancelForNonPaymentAsync(
            BookingInstallment overdue, PaymentAuthorization authorization, DateTime now)
        {
            var booking = overdue.Booking;
            var transition = _stateMachine.Transition(booking.Id, BookingStatus.Cancelled, null,
                $"Cancelled after installment {overdue.Number} remained unpaid beyond the 48-hour grace period");
            if (!transition.Success)
                return transition;

            var deposit = await _deposits.GetByBookingIdAsync(booking.Id);
            if (deposit == null && booking.SecurityDepositAmount > 0)
                return (false, "The authorized security deposit is unavailable for the late-payment compensation.");
            if (deposit != null && deposit.Status is SecurityDepositStatus.Released or SecurityDepositStatus.Captured)
                return (false, "The authorized security deposit is no longer available for the late-payment compensation.");

            var penalty = deposit == null ? 0m : MoneyMath.Round(deposit.Amount * DefaultDepositPenaltyRate);
            var remaining = deposit == null ? 0m : deposit.Amount - deposit.CapturedAmount;
            if (penalty > remaining)
                return (false, "The remaining security deposit is less than the configured non-payment compensation.");

            var remainingRefund = remaining - penalty;
            if (remainingRefund > 0)
            {
                var returned = _paymentMethods.AdjustBalance(authorization.PaymentMethodId, remainingRefund);
                if (!returned.Success)
                    return (false, "Could not release the remaining security deposit: " + returned.Message);

                await _transactions.AddAsync(NewTransaction(TransactionType.SecurityRelease, remainingRefund,
                    authorization, booking.Id, $"booking:{booking.Id}:installment-default:deposit-release",
                    "Remaining security deposit released after missed installment", now));
            }

            if (penalty > 0)
            {
                var payout = new HostPayout
                {
                    BookingId = booking.Id,
                    HostId = booking.Listing.RentalUnit.Property.HostId,
                    PayoutType = PayoutType.DamageCompensation,
                    GrossAmount = penalty,
                    CommissionAmount = 0,
                    PenaltyDeductionAmount = 0,
                    NetAmount = penalty,
                    Currency = booking.Currency,
                    Status = PayoutStatus.Paid,
                    ScheduledAt = now,
                    PaidAt = now
                };
                await _payouts.AddAsync(payout);
                await _transactions.AddAsync(NewTransaction(TransactionType.SecurityCapture, penalty,
                    authorization, booking.Id, $"booking:{booking.Id}:installment-default:deposit-capture",
                    "10% security-deposit compensation for non-payment", now));
                await _transactions.AddAsync(new FinancialTransaction
                {
                    TransactionType = TransactionType.Payout,
                    Amount = penalty,
                    Currency = booking.Currency,
                    Status = TransactionStatus.Completed,
                    IdempotencyKey = $"booking:{booking.Id}:installment-default:host-compensation",
                    Reason = "Security-deposit compensation for non-payment",
                    CreatedAt = now,
                    CompletedAt = now,
                    BookingId = booking.Id,
                    HostPayout = payout
                });
            }

            if (deposit != null)
            {
                deposit.CapturedAmount += penalty;
                deposit.ReleasedAt = now;
                deposit.Status = deposit.CapturedAmount >= deposit.Amount
                    ? SecurityDepositStatus.Captured
                    : penalty == 0 ? SecurityDepositStatus.Released : SecurityDepositStatus.PartiallyCaptured;
            }

            var installments = await _installments.GetByBookingIdAsync(booking.Id);
            foreach (var item in installments.Where(x => x.Status is BookingInstallmentStatus.Pending or BookingInstallmentStatus.PastDue))
                item.Status = BookingInstallmentStatus.Cancelled;

            await _installments.SaveChangesAsync();
            return (true, "Booking cancelled for non-payment and the deposit compensation applied.");
        }

        private static FinancialTransaction NewTransaction(TransactionType type, decimal amount,
            PaymentAuthorization authorization, int bookingId, string key, string reason, DateTime now) => new()
        {
            TransactionType = type,
            Amount = amount,
            Currency = authorization.Currency,
            Status = TransactionStatus.Completed,
            IdempotencyKey = key,
            Reason = reason,
            CreatedAt = now,
            CompletedAt = now,
            BookingId = bookingId,
            PaymentAuthorizationId = authorization.Id
        };
    }
}
