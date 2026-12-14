using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ReleasePayoutsTask : IMaintenanceTask
    {
        private readonly IHostPayoutRepository _payouts;
        private readonly IDisputeResolutionReadRepository _disputes;
        private readonly IPayoutService _payoutService;
        private readonly ITransactionManager _tm;

        public ReleasePayoutsTask(IHostPayoutRepository payouts, IDisputeResolutionReadRepository disputes,
            IPayoutService payoutService, ITransactionManager tm)
        {
            _payouts = payouts; _disputes = disputes; _payoutService = payoutService; _tm = tm;
        }

        public string Name => "ReleasePayouts";

        public (bool Success, string Message) Run() => RunAsync().GetAwaiter().GetResult();

        private async Task<(bool, string)> RunAsync()
        {
            // Read-only snapshot of Pending + OnHold rental payouts that are due.
            var due = await _payouts.GetDueRentalPayoutsAsync(DateTime.UtcNow);

            int paid = 0, held = 0, resumed = 0;
            var failures = new List<string>();

            foreach (var item in due)
            {
                // Every payout starts from a clean tracker, so a failed one cannot leak into the next.
                _payouts.ClearTracking();

                using var tx = _tm.Begin();
                try
                {
                    var payout = await _payouts.GetByIdAsync(item.Id);
                    if (payout is null
                        || (payout.Status != PayoutStatus.Pending && payout.Status != PayoutStatus.OnHold))
                    {
                        tx.Rollback();   // changed since the snapshot (released from the Admin page, cancelled, ...)
                        continue;
                    }

                    var wasOnHold = payout.Status == PayoutStatus.OnHold;

                    if (await _disputes.HasOpenDisputeAsync(payout.BookingId))
                    {
                        if (!wasOnHold)
                        {
                            payout.Status = PayoutStatus.OnHold;
                            await _payouts.SaveChangesAsync();
                            held++;
                        }
                        tx.Commit();
                        continue;
                    }

                    // The dispute is closed: put the payout back in the queue, then release it in the same transaction.
                    if (wasOnHold) payout.Status = PayoutStatus.Pending;

                    var result = await _payoutService.ReleaseAsync(payout.Id, null);
                    if (!result.Success)
                    {
                        tx.Rollback();
                        failures.Add($"#{item.Id}: {result.Message}");
                        continue;
                    }

                    tx.Commit();
                    paid++;
                    if (wasOnHold) resumed++;
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    failures.Add($"#{item.Id}: {ex.GetBaseException().Message}");
                }
            }

            var message = $"Paid {paid} payout(s) ({resumed} resumed after a dispute), put {held} on hold, {failures.Count} failed.";
            if (failures.Count > 0)
                message += " Failures: " + string.Join(" | ", failures.Take(5));

            return (failures.Count == 0, message);
        }
    }
}