using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IHostHostingRepository
    {
        List<Property> GetProperties(string hostId);
        Property? GetProperty(string hostId, int propertyId);
        (bool Success, string Message) AddProperty(Property property);
        (bool Success, string Message) UpdateProperty(Property property);
        (bool Success, string Message) DeactivateProperty(string hostId, int propertyId);

        RentalUnit? GetUnit(string hostId, int unitId);
        (bool Success, string Message) AddUnit(RentalUnit unit);
        (bool Success, string Message) UpdateUnit(RentalUnit unit);
        (bool Success, string Message) DeactivateUnit(string hostId, int unitId);

        Listing? GetListing(string hostId, int listingId);
        Listing? GetListingByUnit(string hostId, int unitId);
        (bool Success, string Message) UpdateListing(Listing listing);
        (bool Success, string Message) AddPrice(ListingPrice price);
        (bool Success, string Message) AddImage(ListingImage image);
        (bool Success, string Message) SetPrimaryImage(string hostId, int listingId, int imageId);
        (bool Success, string Message) DeleteImage(string hostId, int listingId, int imageId);
        (bool Success, string Message) SetListingStatus(string hostId, int listingId, Sakan.DAL.Enums.Listing.ListingStatus status);
    }
}
