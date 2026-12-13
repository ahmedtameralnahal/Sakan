using Sakan.BLL.ModelVM.Hosting;

namespace Sakan.BLL.Service.Abstraction
{
    
    public interface IHostListingService 
    {
        
        (bool Success, string Message, HostListingFormVM? Data) GetForEdit(int rentalUnitId, string hostId);
        void FillOptions(HostListingFormVM model, string hostId); 
        (bool Success, string Message, int Data) Save(HostListingFormVM model, string hostId); 

        
        (bool Success, string Message, HostListingPricesVM? Data) GetPrices(int listingId, string hostId);
        (bool Success, string Message) SavePrice(int listingId, string period, decimal price, string hostId);
        (bool Success, string Message) DeletePrice(int listingId, int priceId, string hostId);

        
        (bool Success, string Message, HostListingImagesVM? Data) GetImages(int listingId, string hostId);
        (bool Success, string Message) AddImages(int listingId, List<UploadFileVM> files, string hostId);
        (bool Success, string Message) SetPrimary(int listingId, int imageId, string hostId);
        (bool Success, string Message) MoveImage(int listingId, int imageId, bool up, string hostId);
        (bool Success, string Message) DeleteImage(int listingId, int imageId, string hostId);

        
        (bool Success, string Message, HostListingReviewVM? Data) GetReview(int listingId, string hostId);
        (bool Success, string Message) Publish(int listingId, string hostId);
        (bool Success, string Message) Unpublish(int listingId, string hostId);
    }
}
