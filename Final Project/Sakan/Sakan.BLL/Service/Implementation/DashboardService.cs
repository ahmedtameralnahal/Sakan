using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;
using VStatus = Sakan.DAL.Enums.IdentityVerification.Status;

namespace Sakan.BLL.Service.Implementation
{
    internal class DashboardService : IDashboardService
    {
        private readonly IApplicationUserRepo _users;
        private readonly IIdentityVerificationRepo _verifications;
        private readonly IAuditLogRepo _logs;
        private readonly IPropertiesStatsService _properties;
        private readonly IBookingsStatsService _bookings;
        private readonly IFinanceStatsService _finance;
        private readonly ITrustStatsService _trust;

        public DashboardService(
            IApplicationUserRepo users,
            IIdentityVerificationRepo verifications,
            IAuditLogRepo logs,
            IPropertiesStatsService properties,
            IBookingsStatsService bookings,
            IFinanceStatsService finance,
            ITrustStatsService trust)
        {
            _users = users;
            _verifications = verifications;
            _logs = logs;
            _properties = properties;
            _bookings = bookings;
            _finance = finance;
            _trust = trust;
        }

        public (bool Success, string Message, DashboardVM Data) Get()
        {
            var vm = new DashboardVM();

            var (usersOk, _, _, totalUsers) = _users.Search(null, null, 1, 1);
            var (activeOk, _, _, activeUsers) = _users.Search(null, true, 1, 1);
            var (pendingOk, _, _, pending) = _verifications.GetPaged(VStatus.Pending, 1, 1);
            var (logsOk, _, recent, totalLogs) = _logs.GetPaged(null, null, null, null, 1, 5);

            vm.Cards.Add(new StatItem { Label = "Users", Value = usersOk ? totalUsers.ToString("N0") : "-", Url = "/AdminUsers" });
            vm.Cards.Add(new StatItem { Label = "Active users", Value = activeOk ? activeUsers.ToString("N0") : "-", Url = "/AdminUsers?isActive=true" });
            vm.Cards.Add(new StatItem { Label = "Pending verifications", Value = pendingOk ? pending.ToString("N0") : "-", Url = "/AdminVerifications?status=Pending" });
            vm.Cards.Add(new StatItem { Label = "Audit entries", Value = logsOk ? totalLogs.ToString("N0") : "-", Url = "/AdminAuditLog" });
            vm.Cards.AddRange(_properties.GetStats());
            vm.Cards.AddRange(_bookings.GetStats());
            vm.Cards.AddRange(_finance.GetStats());
            vm.Cards.AddRange(_trust.GetStats());

            if (logsOk)
            {
                foreach (var log in recent)
                {
                    vm.RecentActivity.Add(new AuditRowVM
                    {
                        Id = log.Id,
                        At = EgyptTime.Format(log.At),
                        Actor = log.Actor?.FullName ?? log.ActorId,
                        Action = log.Action,
                        EntityType = log.EntityType,
                        EntityId = log.EntityId,
                        Details = string.IsNullOrWhiteSpace(log.Details) ? "-" : log.Details
                    });
                }
            }

            return (true, "", vm);
        }
    }
}