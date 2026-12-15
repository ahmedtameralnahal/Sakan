using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest)]
    public class TripsController : UserBaseController
    {
        private readonly ITripsService _trips;

        public TripsController(ITripsService trips)
        {
            _trips = trips;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var result = _trips.GetMyTrips(CurrentUserId, 1, 50);
            if (!result.Success)
                TempData["Error"] = result.Message;

            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _trips.GetDetails(id, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            var result = _trips.Cancel(id, CurrentUserId);
            if (result.Success)
                TempData["Success"] = result.Message;
            else
                TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}