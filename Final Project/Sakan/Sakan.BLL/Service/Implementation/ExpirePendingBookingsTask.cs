using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Service.Implementation
{
    internal class ExpirePendingBookingsTask : BookingMaintenanceTaskBase
    {
        public ExpirePendingBookingsTask(IServiceScopeFactory scopeFactory) : base(scopeFactory) { }

        public override string Name => "ExpirePendingBookings";
        protected override BookingStatus FromStatus => BookingStatus.Pending;
        protected override BookingStatus ToStatus => BookingStatus.Expired;
        protected override string Reason => "Host did not respond in time";

        protected override (bool Success, string Message) AfterTransition(IServiceProvider services, int bookingId)
        {
            return services.GetRequiredService<IPaymentService>().ReleaseAuthorization(bookingId);
        }
    }
}