using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.Booking;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostBookingsController : UserBaseController
    {
        private readonly IHostBookingsService _bookings;

        public HostBookingsController(IHostBookingsService bookings)
        {
            _bookings = bookings;
        }

        [HttpGet]
        public async Task<IActionResult> Index(BookingStatus? status)
        {
            var result = await _bookings.GetBookings(CurrentUserId, status, 1, 50);
            if (!result.Success)
                TempData["Error"] = result.Message;

            ViewBag.Status = status;
            return View(result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _bookings.GetDetails(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }
    }
}