using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostRequestsService : IHostRequestsService
    {
        private readonly IBookingRepository _bookings;
        private readonly IUserProfileService _profiles;

        public HostRequestsService(IBookingRepository bookings, IUserProfileService profiles)
        {
            _bookings = bookings;
            _profiles = profiles;
        }

        public async Task<(bool Success, string Message, List<HostRequestVM> Data)> GetPending(string hostId)
        {
            if (string.IsNullOrWhiteSpace(hostId))
                return (false, "User not found.", new List<HostRequestVM>());

            var result = _bookings.GetPendingForHost(hostId);
            if (!result.Success)
                return (false, result.Message, new List<HostRequestVM>());

            var list = new List<HostRequestVM>();

            foreach (var b in result.Data)
            {
                var profile = await _profiles.GetPublicProfile(b.GuestId);

                list.Add(new HostRequestVM
                {
                    BookingId = b.Id,
                    ListingTitle = b.Listing.Title,
                    GuestId = b.GuestId,
                    GuestName = profile.Success && profile.Data != null ? profile.Data.DisplayName : "Guest",
                    GuestVerified = profile.Success && profile.Data != null && profile.Data.IsIdentityVerified,
                    GuestRating = profile.Success && profile.Data != null ? profile.Data.Rating.Average : null,
                    CheckIn = b.CheckIn,
                    CheckOut = b.CheckOut,
                    NumberOfGuests = b.NumberOfGuests,
                    RentalAmount = b.RentalAmount,
                    Currency = b.Currency,
                    ExpiresAt = b.ExpiresAt
                });
            }

            return (true, "", list);
        }
    }
}