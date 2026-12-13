using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostBookingsController : UserBaseController
    {
        private readonly IHostBookingService _hostBookings;
        public HostBookingsController(IHostBookingService hostBookings) => _hostBookings = hostBookings;

        public IActionResult Index()
        {
            var result = _hostBookings.GetBookings(CurrentUserId);
            if (!result.Success) TempData["Error"] = result.Message;
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _hostBookings.GetDetails(CurrentUserId, id);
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
            var result = _hostBookings.Cancel(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
