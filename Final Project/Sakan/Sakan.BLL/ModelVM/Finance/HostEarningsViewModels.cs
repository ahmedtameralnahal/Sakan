namespace Sakan.BLL.ModelVM.Finance;

public class HostEarningsVM
{
    public string Currency { get; set; } = "EGP";
    public decimal UpcomingNet { get; set; }
    public decimal UpcomingAfterPenalties { get; set; }
    public decimal PaidTotal { get; set; }
    public decimal OpenPenaltiesTotal { get; set; }
    public decimal ThisMonthPaid { get; set; }
    public List<PayoutRowVM> Payouts { get; set; } = new();
    public List<HostPenaltyItemVM> OpenPenalties { get; set; } = new();
}

public class HostPenaltyItemVM
{
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class PaymentRowVM
{
    public DateTime CreatedAtUtc { get; set; }
    public string Label { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;   // shown to Admin only
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Status { get; set; } = string.Empty;
}

public class BookingPaymentSummaryVM
{
    public string Currency { get; set; } = "EGP";
    public string BookingStatus { get; set; } = string.Empty;
    public decimal RentalAmount { get; set; }
    public decimal SecurityDepositAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? AuthorizationStatus { get; set; }
    public string? DepositStatus { get; set; }

    // Host and Admin only
    public bool ShowHostSide { get; set; }
    public string? PayoutStatus { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal HostNetAmount { get; set; }
}

public class BookingPaymentsVM
{
    public int BookingId { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsGuest { get; set; }
    public bool IsHost { get; set; }
    public bool IsMessagingOpen { get; set; }
    public BookingPaymentSummaryVM Summary { get; set; } = new();
    public List<PaymentRowVM> Rows { get; set; } = new();
}