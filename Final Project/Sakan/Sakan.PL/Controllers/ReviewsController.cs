using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class ReviewsController : UserBaseController
    {
        private readonly IUserReviewService _reviews;
        public ReviewsController(IUserReviewService reviews) => _reviews = reviews;

        [HttpGet]
        public IActionResult New(int bookingId)
        {
            ViewData["BookingId"] = bookingId;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult New(int bookingId, int rating, string? comment)
        {
            var result = _reviews.Create(CurrentUserId, bookingId, rating, comment);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success
                ? RedirectToAction("Details", "Trips", new { id = bookingId })
                : RedirectToAction(nameof(New), new { bookingId });
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForUser(string id)
        {
            var result = _reviews.GetReceived(id);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(new UserReviewsVM());
            }

            if (result.Data == null)
            {
                return View(new UserReviewsVM());
            }

            ViewData["UserId"] = id;
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Mine()
        {
            var result = _reviews.GetReceived(CurrentUserId);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(new UserReviewsVM());
            }

            if (result.Data == null)
            {
                return View(new UserReviewsVM());
            }

            return View(result.Data);
        }
    }
}