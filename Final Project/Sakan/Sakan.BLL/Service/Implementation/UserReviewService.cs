using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Service.Implementation
{
    internal class UserReviewService : IUserReviewService
    {
        private readonly ApplicationDbContext _db;
        public UserReviewService(ApplicationDbContext db) => _db = db;

        public (bool Success, string Message, RatingVM? Data) GetMine(string userId)
        {
            var ratings = _db.UserReviews.AsNoTracking().Where(r => r.RevieweeId == userId).Select(r => r.Rating).ToList();
            return (true, "", ratings.Count == 0
                ? new RatingVM { Count = 0 }
                : new RatingVM { Average = ratings.Average(), Count = ratings.Count });
        }

        public (bool Success, string Message) Create(string reviewerId, int bookingId, int rating, string? comment)
        {
            if (rating < 1 || rating > 5) return (false, "Rating must be between 1 and 5.");
            if (comment != null && comment.Length > 1000) return (false, "Comment must be at most 1000 characters.");

            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == bookingId);
            if (booking == null) return (false, "Booking not found.");
            if (booking.Status != BookingStatus.Completed) return (false, "Only completed bookings can be reviewed.");

            var isGuest = booking.GuestId == reviewerId;
            var isHost = booking.Listing.RentalUnit.Property.HostId == reviewerId;
            if (!isGuest && !isHost) return (false, "You are not a party to this booking.");

            var revieweeId = isGuest
                ? booking.Listing.RentalUnit.Property.HostId
                : booking.GuestId;

            if (_db.UserReviews.Any(r => r.BookingId == bookingId && r.ReviewerId == reviewerId))
                return (false, "You have already reviewed this booking.");

            _db.UserReviews.Add(new UserReview
            {
                BookingId = bookingId,
                ReviewerId = reviewerId,
                RevieweeId = revieweeId,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            if (isGuest && !_db.ListingReviews.Any(r => r.BookingId == bookingId))
            {
                _db.ListingReviews.Add(new ListingReview
                {
                    BookingId = bookingId,
                    Rating = rating,
                    Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                    CreatedAt = DateTime.UtcNow
                });
            }

            try { _db.SaveChanges(); return (true, "Review submitted."); }
            catch (DbUpdateException) { return (false, "Review submission conflicted. Please refresh."); }
        }

        public (bool Success, string Message, UserReviewsVM? Data) GetReceived(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return (false, "User id is required.", null);

            var rows = _db.UserReviews.AsNoTracking()
                .Where(r => r.RevieweeId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new { r.Id, r.Rating, r.Comment, r.CreatedAt, r.Reviewer.DisplayName, r.Reviewer.FullName })
                .ToList();

            var items = rows.Select(r => new UserReviewItemVM
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                ReviewerName = string.IsNullOrWhiteSpace(r.DisplayName) ? r.FullName : r.DisplayName
            }).ToList();

            var vm = new UserReviewsVM
            {
                Items = items,
                Rating = items.Count == 0
                    ? new RatingVM { Count = 0 }
                    : new RatingVM { Average = items.Average(i => i.Rating), Count = items.Count }
            };

            return (true, "", vm);
        }
    }
}
        
    

