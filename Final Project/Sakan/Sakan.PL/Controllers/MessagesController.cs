using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest + "," + Roles.Host)]
    public class MessagesController : UserBaseController
    {
        private readonly IMessageService _messages;

        public MessagesController(IMessageService messages)
        {
            _messages = messages;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (ok, message, data) = await _messages.GetConversations(CurrentUserId);

            if (!ok)
                TempData["Error"] = message;

            return View(data ?? new List<ConversationCardVM>());
        }

        [HttpGet]
        public async Task<IActionResult> Thread(int id)
        {
            var (ok, message, data) = await _messages.GetThread(CurrentUserId, id);

            if (!ok || data == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            await _messages.MarkRead(CurrentUserId, id);

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string content)
        {
            var (ok, message) = await _messages.Send(CurrentUserId, id, content);

            if (ok)
                TempData["Success"] = message;
            else
                TempData["Error"] = message;

            return RedirectToAction(nameof(Thread), new { id });
        }
    }
}