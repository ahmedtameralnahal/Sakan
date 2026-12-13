using Sakan.BLL.ModelVM.Bookings;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostBookingsService
    {
        Task<(bool Success, string Message, List<HostBookingListItemVM> Data, int TotalCount)> GetBookings(
            string hostId, BookingStatus? status, int page, int pageSize);

        Task<(bool Success, string Message, HostBookingDetailsVM? Data)> GetDetails(string hostId, int bookingId);
    }
}