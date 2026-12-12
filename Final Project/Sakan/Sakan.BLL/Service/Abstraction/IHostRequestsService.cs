using Sakan.BLL.ModelVM.Bookings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostRequestsService
    {
        Task<(bool Success, string Message, List<HostRequestVM> Data)> GetPending(string hostId);
    }
}