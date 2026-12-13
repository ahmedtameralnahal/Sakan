
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Enums.Listing;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous] 
    public class ExploreController : Controller
    {
        private readonly IExploreService _exploreService;
        private readonly IListingService _listings;
        private readonly IUserProfileService _profiles;
        private readonly IReviewQueryService _reviews;

        public ExploreController(
            IExploreService exploreService,
            IListingService listings,
            IUserProfileService profiles,
            IReviewQueryService reviews)
        {
            _exploreService = exploreService;
            _listings = listings;
            _profiles = profiles;
            _reviews = reviews;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ExploreFilterVM filter)
        {
            var result = await _exploreService.Search(filter);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return View(new ExploreVM { Filter = filter });
            }

            return View(result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = _listings.GetDetails(id);
            if (!result.Success || result.Data == null || result.Data.Status != ListingStatus.Published)
            {
                TempData["Error"] = "This listing is not available.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(result.Data.HostId))
            {
                var host = await _profiles.GetPublicProfile(result.Data.HostId);
                if (host.Success)
                    result.Data.Host = host.Data;

                var rating = await _reviews.GetListingRating(result.Data.Id);
                if (rating.Success && rating.Data != null)
                    result.Data.ListingRating = rating.Data;
            }

            return View(result.Data);
        }


    }
}

