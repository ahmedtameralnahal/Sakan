namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostBookingCommandService
    {
        Task<(bool Success, string Message)> Accept(string hostId, int bookingId);

        Task<(bool Success, string Message)> Reject(string hostId, int bookingId, string? reason);

        Task<(bool Success, string Message)> Cancel(string hostId, int bookingId);
    }
}