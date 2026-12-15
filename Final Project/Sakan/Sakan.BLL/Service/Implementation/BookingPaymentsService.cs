using Sakan.BLL.ModelVM.Finance;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Finance;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingPaymentsService : IBookingPaymentsService
    {
        private readonly IFinanceBookingRepository _bookings;
        private readonly IFinancialTransactionRepository _txs;
        private readonly IPaymentAuthorizationRepository _auth;
        private readonly ISecurityDepositRepository _deposits;
        private readonly IHostPayoutRepository _payouts;

        public BookingPaymentsService(IFinanceBookingRepository bookings, IFinancialTransactionRepository txs,
            IPaymentAuthorizationRepository auth, ISecurityDepositRepository deposits,
            IHostPayoutRepository payouts)
        {
            _bookings = bookings; _txs = txs; _auth = auth; _deposits = deposits; _payouts = payouts;
        }

        private static readonly Dictionary<TransactionType, string> Labels = new()
        {
            [TransactionType.Authorization] = "Payment authorized",
            [TransactionType.AuthorizationRelease] = "Authorization released",
            [TransactionType.Capture] = "Rental charged",
            [TransactionType.Refund] = "Refund",
            [TransactionType.SecurityCapture] = "Deposit used for damages",
            [TransactionType.SecurityRelease] = "Deposit released",
            [TransactionType.Payout] = "Payout to host",
            [TransactionType.PlatformFee] = "Platform fee",
            [TransactionType.PenaltyDeduction] = "Penalty deducted"
        };

        private static readonly TransactionType[] HostSide =
            { TransactionType.Payout, TransactionType.PlatformFee, TransactionType.PenaltyDeduction, TransactionType.SecurityCapture };

        public async Task<BookingPaymentsVM?> GetAsync(int bookingId, string userId, bool isAdmin)
        {
            var info = await _bookings.GetInfoAsync(bookingId);
            if (info is null) return null;

            var isGuest = info.GuestId == userId;
            var isHost = info.HostId == userId;
            if (!isAdmin && !isGuest && !isHost) return null;

            var txs = await _txs.GetByBookingIdAsync(bookingId);
            IEnumerable<DAL.Entities.FinancialTransaction> visible = txs;
            if (!isAdmin)
                visible = isGuest
                    ? txs.Where(t => !HostSide.Contains(t.TransactionType) || t.TransactionType == TransactionType.SecurityCapture)
                    : txs.Where(t => HostSide.Contains(t.TransactionType));

            var auth = await _auth.GetByBookingIdAsync(bookingId);
            var deposit = await _deposits.GetByBookingIdAsync(bookingId);
            var payout = await _payouts.GetByBookingAndTypeAsync(bookingId, PayoutType.RentalRelease);
            var showHost = (isAdmin || isHost) && payout is not null;

            return new BookingPaymentsVM
            {
                BookingId = bookingId,
                IsAdmin = isAdmin,
                IsGuest = isGuest,
                IsHost = isHost,
                IsMessagingOpen = info.Status is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn,
                Summary = new BookingPaymentSummaryVM
                {
                    Currency = info.Currency,
                    BookingStatus = info.Status.ToString(),
                    RentalAmount = info.RentalAmount,
                    SecurityDepositAmount = info.SecurityDepositAmount,
                    TotalAmount = info.TotalAmount,
                    AuthorizationStatus = auth?.Status.ToString(),
                    DepositStatus = deposit?.Status.ToString(),
                    ShowHostSide = showHost,
                    PayoutStatus = showHost ? payout!.Status.ToString() : null,
                    CommissionAmount = showHost ? payout!.CommissionAmount : 0,
                    HostNetAmount = showHost ? payout!.NetAmount : 0
                },
                Rows = visible.OrderBy(t => t.CreatedAt).Select(t => new PaymentRowVM
                {
                    CreatedAtUtc = t.CreatedAt,
                    Label = Labels.GetValueOrDefault(t.TransactionType, t.TransactionType.ToString()),
                    TransactionType = t.TransactionType.ToString(),
                    Amount = t.Amount,
                    Currency = t.Currency,
                    Status = t.Status.ToString()
                }).ToList()
            };
        }
    }
}