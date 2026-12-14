using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IListingDetailsRepository
    {
       
        Listing? GetPublishedListing(int listingId);

     
        List<string> GetCurrentResidentIds(int propertyId, int excludeUnitId, DateTime fromUtc, DateTime toUtc);

        List<ListingReviewRow> GetReviews(int listingId, int take);
    }
} 
