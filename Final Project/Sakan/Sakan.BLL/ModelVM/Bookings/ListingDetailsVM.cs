using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Profiles;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.ModelVM.Bookings
{
    public class ListingDetailsVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ListingStatus Status { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal SecurityDepositAmount { get; set; }
        public int? MinStayDays { get; set; }
        public int? MaxStayDays { get; set; }
        public bool RequiresHostApproval { get; set; }
        public int RentalUnitId { get; set; }
        public int MaxGuests { get; set; }
        public bool IsUnitActive { get; set; }
        public TimeOnly CheckInTime { get; set; }
        public TimeOnly CheckOutTime { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public string PolicyName { get; set; } = string.Empty;
        public string HostId { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public PublicProfileVM? Host { get; set; }
        public RatingVM ListingRating { get; set; } = new();
        public List<ResidentVM> Residents { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public List<ListingPriceVM> Prices { get; set; } = new();
        public List<ListingImageVM> Images { get; set; } = new();
    }

    public class ListingPriceVM
    {
        public PricingPeriod Period { get; set; }
        public decimal Price { get; set; }
    }

    public class ResidentVM
    {
        public string DisplayName { get; set; } = string.Empty;
    }

    public class ListingImageVM
    {
        public int Id { get; set; }
        public string StorageKey { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsPrimary { get; set; }
    }
}