namespace Sakan.BLL.ModelVM.Bookings
{
    public class InstallmentAlertVM
    {
        public int BookingId { get; set; }
        public int InstallmentNumber { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public int? PaymentMethodId { get; set; }
        public string? PaymentMethodTitle { get; set; }
        public DateTime GraceEndsAtUtc { get; set;}
    }
}
