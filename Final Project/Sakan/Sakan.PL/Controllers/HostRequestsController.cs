using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostRequestsController : UserBaseController
    {
        private readonly IHostBookingService _hostBookings;
        public HostRequestsController(IHostBookingService hostBookings) => _hostBookings = hostBookings;

        public IActionResult Index()
        {
            var result = _hostBookings.GetRequests(CurrentUserId);
            if (!result.Success) TempData["Error"] = result.Message;
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Accept(int id)
        {
            var result = _hostBookings.Accept(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reject(int id)
        {
            var result = _hostBookings.Reject(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
