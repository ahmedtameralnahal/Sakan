using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class BookingDetailsVM
    {
        public int Id { get; set; }
        public int ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string GuestId { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public BookingStatus Status { get; set; }
        public bool CanMessage => Status is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn;
        public bool HasReviewed { get; set; }
        public DateTime CheckIn { get; set;}
        public DateTime CheckOut { get; set; }
        public int NumberOfGuests { get; set; }
        public bool HostApprovalRequired { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal RentalAmount { get; set; }
        public decimal SecurityDepositAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal CommissionRate { get; set; }
        public string? PricingBreakdown { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public DateTime? IssueWindowEndsAt { get; set; }
        public DateTime? DamageWindowEndsAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public List<BookingInstallmentVM> Installments { get; set; } = new();
        public List<BookingStatusHistoryVM> History { get; set; } = new();
    }

    public class BookingInstallmentVM
    {
        public int Number { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime? GraceEndsAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class BookingStatusHistoryVM
    {
        public BookingStatus? OldStatus { get; set; }
        public BookingStatus NewStatus { get; set; }
        public string? Reason { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}