using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostRequestsController : UserBaseController
    {
        private readonly IHostRequestsService _requests;
        private readonly IHostBookingCommandService _commands;

        public HostRequestsController(IHostRequestsService requests, IHostBookingCommandService commands)
        {
            _requests = requests;
            _commands = commands;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await _requests.GetPending(CurrentUserId);
            if (!result.Success)
                TempData["Error"] = result.Message;

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var result = await _commands.Accept(CurrentUserId, id);
            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            var result = await _commands.Reject(CurrentUserId, id, reason);
            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}