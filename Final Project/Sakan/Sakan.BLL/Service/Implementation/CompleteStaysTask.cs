using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class CompleteStaysTask : IMaintenanceTask
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;

        public CompleteStaysTask(ApplicationDbContext db, ITransactionManager transactions, BookingStateMachine states)
        {
            _db = db; _transactions = transactions; _states = states;
        }

        public string Name => "CompleteStays";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var ids = _db.Bookings.AsNoTracking()
                .Where(b => b.Status == BookingStatus.CheckedIn && b.CheckOut <= now)
                .Select(b => b.Id).ToList();

            var processed = 0;
            var failed = 0;
            foreach (var id in ids)
            {
                using var tx = _transactions.Begin();
                try
                {
                    var transition = _states.Transition(id, BookingStatus.Completed, null, "Stay automatically completed");
                    if (!transition.Success) { tx.Rollback(); failed++; continue; }
                    tx.Commit(); processed++;
                }
                catch (Exception)
                {
                    tx.Rollback();
                    failed++;
                }
            }
            return (failed == 0, $"Completed {processed} stay(s), {failed} failed.");
        }
    }
}
