using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class BookingService : IBookingService
    {
        private readonly IBookingRepository _bookingRepo;

        public BookingService(IBookingRepository bookingRepo)
        {
            _bookingRepo = bookingRepo;
        }

        public (bool Success, string Message, List<BookingListItemVM> Data, int TotalCount) Search(
            BookingStatus? status, string? guestId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize)
        {
            var result = _bookingRepo.Search(status, guestId, fromUtc, toUtc, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<BookingListItemVM>(), 0);

            var items = result.Data.Select(b => new BookingListItemVM
            {
                Id = b.Id,
                ListingTitle = b.Listing?.Title ?? string.Empty,
                GuestName = b.Guest?.FullName ?? string.Empty,
                Status = b.Status,
                CheckIn = b.CheckIn,
                CheckOut = b.CheckOut,
                TotalAmount = b.TotalAmount,
                Currency = b.Currency,
                CreatedAt = b.CreatedAt
            }).ToList();

            return (true, "", items, result.TotalCount);
        }

        public (bool Success, string Message, BookingDetailsVM? Data) GetDetails(int id)
        {
            var result = _bookingRepo.GetDetails(id);
            if (!result.Success || result.Data == null)
                return (false, result.Message, null);

            var b = result.Data;
            var vm = new BookingDetailsVM
            {
                Id = b.Id,
                ListingId = b.ListingId,
                ListingTitle = b.Listing?.Title ?? string.Empty,
                GuestId = b.GuestId,
                GuestName = b.Guest?.FullName ?? string.Empty,
                Status = b.Status,
                CheckIn = b.CheckIn,
                CheckOut = b.CheckOut,
                NumberOfGuests = b.NumberOfGuests,
                HostApprovalRequired = b.HostApprovalRequired,
                Currency = b.Currency,
                RentalAmount = b.RentalAmount,
                SecurityDepositAmount = b.SecurityDepositAmount,
                TotalAmount = b.TotalAmount,
                CommissionRate = b.CommissionRate,
                PricingBreakdown = b.PricingBreakdown,
                ExpiresAt = b.ExpiresAt,
                IssueWindowEndsAt = b.IssueWindowEndsAt,
                DamageWindowEndsAt = b.DamageWindowEndsAt,
                CreatedAt = b.CreatedAt,
                ConfirmedAt = b.ConfirmedAt,
                CancelledAt = b.CancelledAt,
                Installments = b.Installments.OrderBy(i => i.Number).Select(i => new BookingInstallmentVM
                {
                    Number = i.Number,
                    Amount = i.Amount,
                    DueAt = i.DueAt,
                    GraceEndsAt = i.GraceEndsAt,
                    PaidAt = i.PaidAt,
                    Status = i.Status.ToString()
                }).ToList(),
                History = b.StatusHistory
                    .OrderBy(h => h.ChangedAt)
                    .Select(h => new BookingStatusHistoryVM
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        Reason = h.Reason,
                        ChangedAt = h.ChangedAt
                    }).ToList()
            };

            return (true, "", vm);
        }
    }
}