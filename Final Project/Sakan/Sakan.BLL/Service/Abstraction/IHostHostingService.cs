using Sakan.BLL.ModelVM.Hosting;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostHostingService
    {
        (bool Success, string Message, List<HostPropertyVM> Data) GetProperties(string hostId);
        (bool Success, string Message, HostPropertyVM? Data) GetProperty(string hostId, int propertyId);
        (bool Success, string Message) SaveProperty(string hostId, HostPropertyVM vm);
        (bool Success, string Message) DeactivateProperty(string hostId, int propertyId);

        (bool Success, string Message, List<HostUnitVM> Data) GetUnits(string hostId, int propertyId);
        (bool Success, string Message, HostUnitVM? Data) GetUnit(string hostId, int unitId);
        (bool Success, string Message) SaveUnit(string hostId, HostUnitVM vm);
        (bool Success, string Message) DeactivateUnit(string hostId, int unitId);

        (bool Success, string Message, HostListingVM? Data) GetListing(string hostId, int listingId);
        (bool Success, string Message, int? ListingId) GetListingIdByUnit(string hostId, int unitId);
        (bool Success, string Message) SaveListing(string hostId, HostListingVM vm);
        (bool Success, string Message) SavePrice(string hostId, int listingId, HostListingPriceVM vm);
        (bool Success, string Message) SetPrimaryImage(string hostId, int listingId, int imageId);
        (bool Success, string Message) DeleteImage(string hostId, int listingId, int imageId);
        (bool Success, string Message) Publish(string hostId, int listingId);
        (bool Success, string Message) Unpublish(string hostId, int listingId);
        (bool Success, string Message) AddImage(string hostId, int listingId, Stream content, string fileName, long length);
    }
}
