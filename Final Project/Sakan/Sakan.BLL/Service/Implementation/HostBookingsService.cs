using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostBookingsService : IHostBookingsService
    {
        private readonly IBookingRepository _bookings;
        private readonly IListingRepository _listings;
        private readonly IUserProfileService _profiles;

        public HostBookingsService(IBookingRepository bookings, IListingRepository listings, IUserProfileService profiles)
        {
            _bookings = bookings;
            _listings = listings;
            _profiles = profiles;
        }

        public async Task<(bool Success, string Message, List<HostBookingListItemVM> Data, int TotalCount)> GetBookings(
            string hostId, BookingStatus? status, int page, int pageSize)
        {
            if (string.IsNullOrWhiteSpace(hostId))
                return (false, "User not found.", new List<HostBookingListItemVM>(), 0);

            var result = _bookings.SearchForHost(hostId, status, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<HostBookingListItemVM>(), 0);

            var list = new List<HostBookingListItemVM>();
            foreach (var b in result.Data)
            {
                var profile = await _profiles.GetPublicProfile(b.GuestId);

                list.Add(new HostBookingListItemVM
                {
                    BookingId = b.Id,
                    ListingTitle = b.Listing.Title,
                    GuestName = profile.Success && profile.Data != null ? profile.Data.DisplayName : "Guest",
                    Status = b.Status,
                    CheckIn = b.CheckIn,
                    CheckOut = b.CheckOut,
                    RentalAmount = b.RentalAmount,
                    Currency = b.Currency
                });
            }

            return (true, "", list, result.TotalCount);
        }

        public async Task<(bool Success, string Message, HostBookingDetailsVM? Data)> GetDetails(string hostId, int bookingId)
        {
            var result = _bookings.GetDetails(bookingId);
            if (!result.Success || result.Data == null)
                return (false, "Booking not found.", null);

            var b = result.Data;

            var host = _listings.GetHostId(b.ListingId);
            if (!host.Success || host.Data != hostId)
                return (false, "Booking not found.", null);

            var profile = await _profiles.GetPublicProfile(b.GuestId);
            var commission = MoneyMath.Percent(b.RentalAmount, b.CommissionRate);

            var vm = new HostBookingDetailsVM
            {
                Booking = new BookingDetailsVM
                {
                    Id = b.Id,
                    ListingId = b.ListingId,
                    ListingTitle = b.Listing.Title,
                    GuestId = b.GuestId,
                    GuestName = profile.Success && profile.Data != null ? profile.Data.DisplayName : "Guest",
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
                    ExpiresAt = b.ExpiresAt,
                    CreatedAt = b.CreatedAt,
                    ConfirmedAt = b.ConfirmedAt,
                    CancelledAt = b.CancelledAt,
                    History = b.StatusHistory.Select(h => new BookingStatusHistoryVM
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        Reason = h.Reason,
                        ChangedAt = h.ChangedAt
                    }).ToList()
                },
                GuestVerified = profile.Success && profile.Data != null && profile.Data.IsIdentityVerified,
                GuestRating = profile.Success && profile.Data != null ? profile.Data.Rating.Average : null,
                CommissionAmount = commission,
                NetAmount = b.RentalAmount - commission
            };

            return (true, "", vm);
        }
    }
}