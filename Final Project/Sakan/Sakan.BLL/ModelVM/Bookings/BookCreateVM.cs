using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.ModelVM.Profiles;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class BookCreateVM
    {
        public CreateBookingVM Form { get; set; } = new();
        public string ListingTitle { get; set; } = string.Empty;
        public bool RequiresHostApproval { get; set; }
        public PriceQuoteVM? Quote { get; set; }
        public string? QuoteError { get; set; }
        public decimal InitialRentalInstallment { get; set; }
        public decimal AmountDueNow { get; set; }
        public int InstallmentCount { get; set; }
        public bool HasDefaultPaymentMethod { get; set; }
        public List<PaymentMethodVM> PaymentMethods { get; set; } = new();
    }
}