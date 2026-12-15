using System.ComponentModel.DataAnnotations;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.ModelVM.Trust
{
    public class NewIssueVM
    {
        [Required]
        public int BookingId { get; set; }
        [Required]
        public DisputeCategory Category { get; set; }
        [Required, StringLength(2000)]
        public string Description { get; set; } = string.Empty;
    }

    public class NewDamageClaimVM
    {
        [Required]
        public int BookingId { get; set; }
        [Range(typeof(decimal), "0.01", "100000000")]
        public decimal ClaimedAmount { get; set; }
        [Required, StringLength(2000)]
        public string Description { get; set; } = string.Empty;
    }

    public class UserDisputeVM
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public bool IsHostView { get; set; }
        public DisputeType Type { get; set;}
        public DisputeCategory Category { get; set; }
        public DisputeStatus Status { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal? ClaimedAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<UserEvidenceVM> Evidences { get; set; } = new();
    }

    public class UserEvidenceVM
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
    }
}
