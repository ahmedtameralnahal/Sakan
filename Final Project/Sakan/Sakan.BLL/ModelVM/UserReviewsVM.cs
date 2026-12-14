namespace Sakan.BLL.ModelVM
{
    public class UserReviewItemVM
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class UserReviewsVM
    {
        public RatingVM Rating { get; set; } = new();
        public List<UserReviewItemVM> Items { get; set; } = new();
    }
}