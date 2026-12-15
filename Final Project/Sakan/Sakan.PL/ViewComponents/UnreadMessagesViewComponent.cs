using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.ViewComponents
{
    public class UnreadMessagesViewComponent : ViewComponent
    {
        private readonly IMessageService _messages;

        public UnreadMessagesViewComponent(IMessageService messages) => _messages = messages;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = HttpContext.User;
            if (!user.IsInRole(Roles.Guest) && !user.IsInRole(Roles.Host))
                return Content(string.Empty);

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Content(string.Empty);

            var unreadCount = await _messages.GetUnreadCount(userId);
            return unreadCount > 0 ? View(unreadCount) : Content(string.Empty);
        }
    }
}
