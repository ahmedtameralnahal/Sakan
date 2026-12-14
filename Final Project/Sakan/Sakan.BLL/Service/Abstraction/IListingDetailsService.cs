using Sakan.BLL.ModelVM.Explore;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IListingDetailsService
    {
        
        Task<(bool Success, string Message, ListingDetailsVM? Data)> GetDetails(int listingId, string? userId, DateTime? checkIn, DateTime? checkOut);
    }
}
