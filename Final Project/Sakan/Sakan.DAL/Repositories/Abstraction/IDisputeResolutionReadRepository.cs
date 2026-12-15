namespace Sakan.DAL.Repositories.Abstraction
{
    internal class ResolutionInfo
    {
        public int ResolutionId { get; set; }
        public int BookingId { get; set; }
        public bool IsDamageClaim { get; set; }
        public decimal GuestRefundAmount { get; set; }
        public decimal HostReleaseAmount { get; set; }
        public decimal DepositCapturedAmount { get; set; }
        public decimal ClaimedAmount { get; set; }
        public decimal RentalAmount { get; set; }
        public decimal CommissionRate { get; set; }
    }

    // Read-only access to M5's data. Every M5 property name used by M4 lives in the implementation of this interface.
    internal interface IDisputeResolutionReadRepository
    {
        Task<ResolutionInfo?> GetInfoAsync(int resolutionId);

        // Payout release is blocked while any dispute on the booking is Open or UnderReview
        Task<bool> HasOpenDisputeAsync(int bookingId);

        // Deposit release is blocked by an UnderReview dispute or an Open DamageClaim
        Task<bool> HasDepositBlockingDisputeAsync(int bookingId);
    }
}