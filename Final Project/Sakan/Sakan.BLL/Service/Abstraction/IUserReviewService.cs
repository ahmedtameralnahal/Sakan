using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IUserReviewService
    {
        (bool Success, string Message, RatingVM? Data) GetMine(string userId);
        (bool Success, string Message) Create(string reviewerId, int bookingId, int rating, string? comment);
        (bool Success, string Message, UserReviewsVM? Data) GetReceived(string userId);
    }
}
