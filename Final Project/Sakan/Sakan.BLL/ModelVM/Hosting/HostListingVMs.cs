using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Hosting
{
    public class ChecklistItemVM
    {
        public string Text { get; set; } = string.Empty;
        public bool Done { get; set; }
    }

    public class ListingChecklistVM
    {
        public List<ChecklistItemVM> Items { get; set; } = new();
        public bool CanPublish { get; set; }
        public bool IsSuspended { get; set; }
    }

    
    
    public class HostListingPageVM
    {
        public int ListingId { get; set; } 
        public int RentalUnitId { get; set; }
        public string? UnitName { get; set; }
        public string? PropertyTitle { get; set; }
        public string? Status { get; set; }
        public string? ActiveTab { get; set; }
        public ListingChecklistVM Checklist { get; set; } = new();
    }

    public class PolicyOptionVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class HostListingFormVM : HostListingPageVM
    {
        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Choose a cancellation policy.")]
        public int CancellationPolicyId { get; set; }

        [Range(typeof(decimal), "0", "10000000")]
        public decimal SecurityDepositAmount { get; set; }

        [Range(1, 3650)]
        public int? MinStayDays { get; set; }

        [Range(1, 3650)]
        public int? MaxStayDays { get; set; }

        [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use the format HH:mm.")]
        public string CheckInTime { get; set; } = "14:00";

        [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use the format HH:mm.")]
        public string CheckOutTime { get; set; } = "12:00";

        public bool RequiresHostApproval { get; set; }

        public List<PolicyOptionVM> Policies { get; set; } = new();
    }

    public class PriceRowVM
    {
        public int Id { get; set; }
        public string Period { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class HostListingPricesVM : HostListingPageVM
    {
        public List<PriceRowVM> Items { get; set; } = new();
        public List<string> Periods { get; set; } = new();
    }

    public class ImageRowVM
    {
        public int Id { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class HostListingImagesVM : HostListingPageVM
    {
        public List<ImageRowVM> Items { get; set; } = new();
    }

    public class HostListingReviewVM : HostListingPageVM
    {
        public bool CanUnpublish { get; set; }
    }

    
    public class UploadFileVM
    {
        public string FileName { get; set; } = string.Empty;
        public long Length { get; set; }
        public Stream Content { get; set; } = Stream.Null;
    }
}
