using Sakan.BLL.ModelVM.Bookings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IBookingInstallmentService
    {
        Task<(bool Success, string Message)> ProcessDueInstallmentsAsync();
        Task<(bool Success, string Message, InstallmentAlertVM? Data)> GetPastDueAlertAsync(string guestId);
    }
}
