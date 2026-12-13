namespace Sakan.DAL.Repositories.Abstraction
{
    public class ListingReviewRow
    {
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
    }
} 

