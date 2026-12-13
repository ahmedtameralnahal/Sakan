using Microsoft.EntityFrameworkCore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class StartStaysTask : IMaintenanceTask
    {
        private readonly ApplicationDbContext _db;
        private readonly ITransactionManager _transactions;
        private readonly BookingStateMachine _states;

        public StartStaysTask(ApplicationDbContext db, ITransactionManager transactions, BookingStateMachine states)
        {
            _db = db; _transactions = transactions; _states = states;
        }

        public string Name => "StartStays";

        public (bool Success, string Message) Run()
        {
            var now = DateTime.UtcNow;
            var ids = _db.Bookings.AsNoTracking()
                .Where(b => b.Status == BookingStatus.Confirmed && b.CheckIn <= now)
                .Select(b => b.Id).ToList();

            var processed = 0;
            foreach (var id in ids)
            {
                using var tx = _transactions.Begin();
                try
                {
                    var transition = _states.Transition(id, BookingStatus.CheckedIn, null, "Stay automatically started");
                    if (!transition.Success) { tx.Rollback(); continue; }
                    tx.Commit(); processed++;
                }
                catch { tx.Rollback(); }
            }
            return (true, $"Started {processed} stay(s).");
        }
    }
}
