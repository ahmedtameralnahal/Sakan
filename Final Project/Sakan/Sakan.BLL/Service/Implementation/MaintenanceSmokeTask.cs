using Sakan.BLL.Service.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class MaintenanceSmokeTask : IMaintenanceTask
    {
        public string Name => "Maintenance runner smoke check";

        public (bool Success, string Message) Run()
        {
            return (true, "Maintenance runner is active and the task completed successfully.");
        }
    }
}
