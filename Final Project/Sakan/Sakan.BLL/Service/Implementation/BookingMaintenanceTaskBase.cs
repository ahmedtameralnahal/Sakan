using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal abstract class BookingMaintenanceTaskBase : IMaintenanceTask
    {
        private readonly IServiceScopeFactory _scopeFactory;

        protected BookingMaintenanceTaskBase(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public abstract string Name { get; }
        protected abstract BookingStatus FromStatus { get; }
        protected abstract BookingStatus ToStatus { get; }
        protected abstract string Reason { get; }

        protected virtual (bool Success, string Message) AfterTransition(IServiceProvider services, int bookingId)
            => (true, "");

        public (bool Success, string Message) Run()
        {
            List<int> ids;

            using (var scope = _scopeFactory.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                var due = repo.GetDueBookingIds(FromStatus, DateTime.UtcNow);
                if (!due.Success)
                    return (false, due.Message);

                ids = due.Data;
            }

            int updated = 0, skipped = 0, failed = 0;

            foreach (var id in ids)
            {
                using var scope = _scopeFactory.CreateScope();
                var services = scope.ServiceProvider;
                using var tx = services.GetRequiredService<ITransactionManager>().Begin();

                try
                {
                    var machine = services.GetRequiredService<BookingStateMachine>();

                    var transition = machine.Transition(id, ToStatus, null, Reason);
                    if (!transition.Success)
                    {
                        tx.Rollback();
                        skipped++;
                        continue;
                    }

                    var after = AfterTransition(services, id);
                    if (!after.Success)
                    {
                        tx.Rollback();
                        failed++;
                        continue;
                    }

                    tx.Commit();
                    updated++;
                }
                catch (Exception)
                {
                    tx.Rollback();
                    failed++;
                }
            }

            return (failed == 0, $"{updated} updated, {skipped} skipped, {failed} failed.");
        }
    }
}