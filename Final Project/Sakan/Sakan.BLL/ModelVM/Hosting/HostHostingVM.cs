using System.ComponentModel.DataAnnotations;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.RentalUnit;

namespace Sakan.BLL.ModelVM.Hosting
{
    public class HostPropertyVM
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public PropertyType PropertyType { get; set; }

        [Required]
        public RentalMode RentalMode { get; set; }

        public GenderPreference? GenderPreference { get; set; }
        public bool IsActive { get; set; } = true;
        public string Country { get; set; } = "Egypt";

        [Required, StringLength(100)]
        public string Governorate { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;

        [StringLength(100)]
        public string? District { get; set; }

        [StringLength(200)]
        public string? Street { get; set; }

        [StringLength(20)]
        public string? BuildingNumber { get; set; }

        [StringLength(20)]
        public string? ApartmentNumber { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public int UnitsCount { get; set; }
    }

    public class HostUnitVM
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public UnitType UnitType { get; set; }

        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Range(1, 50)]
        public int MaxGuests { get; set; } = 1;
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public decimal? AreaSqm { get; set; }
        public FurnishingStatus FurnishingStatus { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class HostListingVM
    {
        public int Id { get; set; }
        public int RentalUnitId { get; set; }
        public string PropertyTitle { get; set; } = string.Empty;
        public string UnitName { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(4000)]
        public string Description { get; set; } = string.Empty;
        public decimal SecurityDepositAmount { get; set; }
        public int? MinStayDays { get; set; } = 1;
        public int? MaxStayDays { get; set; } = 90;
        public bool RequiresHostApproval { get; set; }
        public string Status { get; set; } = "Draft";
        public List<HostListingPriceVM> Prices { get; set; } = new();
        public List<HostListingImageVM> Images { get; set; } = new();
        public bool HasPrimaryImage { get; set; }
        public bool PropertyActive { get; set; }
        public bool UnitActive { get; set; }
        public bool HasCancellationPolicy { get; set; }
    }

    public class HostListingPriceVM
    {
        public int Id { get; set; }
        public Sakan.DAL.Enums.ListingPrice.PricingPeriod Period { get; set; }
        [Range(typeof(decimal), "0.01", "100000000")]
        public decimal Price { get; set; }
    }

    public class HostListingImageVM
    {
        public int Id { get; set; }
        public string StorageKey { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsPrimary { get; set; }
    }
}
