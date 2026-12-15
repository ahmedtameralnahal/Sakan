using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Explore;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    [AllowAnonymous] 
    public class ExploreController : Controller
    {
        private readonly IExploreService _exploreService;
        private readonly IListingDetailsService _detailsService;

        public ExploreController(IExploreService exploreService, IListingDetailsService detailsService)
        {
            _exploreService = exploreService;
            _detailsService = detailsService;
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
        public async Task<IActionResult> Details(int id, DateTime? checkIn, DateTime? checkOut, int guests = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _detailsService.GetDetails(id, userId, checkIn, checkOut);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            result.Data.NumberOfGuests = Math.Clamp(guests, 1, Math.Max(1, result.Data.MaxGuests));
            return View(result.Data);
        }
    }
}