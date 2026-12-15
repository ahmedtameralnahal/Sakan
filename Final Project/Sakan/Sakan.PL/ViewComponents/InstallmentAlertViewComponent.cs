using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.ViewComponents
{
    public class InstallmentAlertViewComponent : ViewComponent
    {
        private readonly IBookingInstallmentService _installments;

        public InstallmentAlertViewComponent(IBookingInstallmentService installments) => _installments = installments;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = HttpContext.User;
            if (!user.IsInRole(Roles.Guest))
                return Content(string.Empty);

            var guestId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(guestId))
                return Content(string.Empty);

            var result = await _installments.GetPastDueAlertAsync(guestId);
            if (!result.Success)
                throw new InvalidOperationException("Could not load the installment payment alert: " + result.Message);

            return result.Data == null ? Content(string.Empty) : View(result.Data);
        }
    }
}
