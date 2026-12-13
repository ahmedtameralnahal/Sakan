using Sakan.BLL.ModelVM.Bookings;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostBookingService
    {
        (bool Success, string Message, List<BookingListItemVM> Data) GetRequests(string hostId);
        (bool Success, string Message, List<BookingListItemVM> Data) GetBookings(string hostId);
        (bool Success, string Message, BookingDetailsVM? Data) GetDetails(string hostId, int bookingId);
        (bool Success, string Message) Accept(string hostId, int bookingId);
        (bool Success, string Message) Reject(string hostId, int bookingId);
        (bool Success, string Message) Cancel(string hostId, int bookingId);
    }
}
