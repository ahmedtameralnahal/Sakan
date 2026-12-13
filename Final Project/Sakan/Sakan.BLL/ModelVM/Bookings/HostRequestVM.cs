namespace Sakan.BLL.ModelVM.Bookings
{
    public class HostRequestVM
    {
        public int BookingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string GuestId { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public bool GuestVerified { get; set; }
        public double? GuestRating { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int NumberOfGuests { get; set; }
        public decimal RentalAmount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime? ExpiresAt { get; set; }
    }
}