using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ExpirePendingBookingsTask : IMaintenanceTask
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;
        private readonly IPaymentService _payments;

        public ExpirePendingBookingsTask(ApplicationDbContext db, ITransactionManager transactions,
            BookingStateMachine states, IPaymentService payments)
        {
            _db = db; _transactions = transactions; _states = states; _payments = payments;
        }

        public string Name => "ExpirePendingBookings";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var ids = _db.Bookings.AsNoTracking()
                .Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt != null && b.ExpiresAt <= now)
                .Select(b => b.Id).ToList();

            var processed = 0;
            foreach (var id in ids)
            {
                using var tx = _transactions.Begin();
                try
                {
                    var transition = _states.Transition(id, BookingStatus.Expired, null, "Pending host response expired");
                    if (!transition.Success)
                    {
                        tx.Rollback();
                        continue;
                    }
                    var release = _payments.ReleaseAuthorization(id);
                    if (!release.Success)
                    {
                        tx.Rollback();
                        continue;
                    }
                    tx.Commit(); processed++;
                }
                catch { tx.Rollback(); }
            }
            return (true, $"Expired {processed} pending booking(s).");
        }
    }
}
