using Sakan.DAL.Enums.Booking;

namespace Sakan.DAL.Repositories.Abstraction
{
    internal class FinanceBookingInfo
    {
        public int Id { get; set; }
        public string GuestId { get; set; } = string.Empty;
        public string HostId { get; set; } = string.Empty;
        public decimal RentalAmount { get; set; }
        public decimal? InitialInstallmentAmount { get; set; }
        public decimal SecurityDepositAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal CommissionRate { get; set; }
        public string Currency { get; set; } = "EGP";
        public DateTime CheckIn { get; set; }
        public DateTime? IssueWindowEndsAt { get; set; }
        public BookingStatus Status { get; set; }
    }

    internal interface IFinanceBookingRepository
    {
        Task<FinanceBookingInfo?> GetInfoAsync(int bookingId);
    }
}
