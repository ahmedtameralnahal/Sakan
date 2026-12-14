using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class HostBookingListItemVM
    {
        public int BookingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public BookingStatus Status { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal RentalAmount { get; set; }
        public string Currency { get; set; } = string.Empty;
    }

    public class HostBookingDetailsVM
    {
        public BookingDetailsVM Booking { get; set; } = new();
        public bool GuestVerified { get; set; }
        public double? GuestRating { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal NetAmount { get; set; }

        public bool CanCancel { get; set; }
        public decimal PenaltyRate { get; set; }
        public decimal PenaltyAmount { get; set; }
    }
}