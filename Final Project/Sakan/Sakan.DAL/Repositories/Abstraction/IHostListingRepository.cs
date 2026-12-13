using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IHostListingRepository
    {
        
        RentalUnit? GetOwnedUnit(int unitId, string hostId);

        
        Listing? GetOwnedListing(int listingId, string hostId);

        (bool HasError, string? Error) CreateListing(Listing listing);

        (bool HasError, string? Error) Save(); 

        (bool HasError, string? Error) RemovePrice(ListingPrice price);

        (bool HasError, string? Error) AddImage(ListingImage image);

        (bool HasError, string? Error) RemoveImage(ListingImage image);

        
        (bool HasError, string? Error) SetPrimaryImage(int listingId, int imageId);
    }
}
