using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class ProcessBookingInstallmentsTask : IMaintenanceTask
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public ProcessBookingInstallmentsTask(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

        public string Name => "ProcessBookingInstallments";

        public (bool Success, string Message) Run()
        {
            using var scope = _scopeFactory.CreateScope();
            return scope.ServiceProvider.GetRequiredService<IBookingInstallmentService>()
                .ProcessDueInstallmentsAsync().GetAwaiter().GetResult();
        }
    }
}
