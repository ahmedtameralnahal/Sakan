using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest)]
    public class PaymentMethodsController : UserBaseController
    {
        private readonly IMyPaymentMethodService _service;

        public PaymentMethodsController(IMyPaymentMethodService service)
        {
            _service = service;
        }

        public IActionResult Index(string? returnUrl = null, int? focusPaymentMethodId = null)
        {
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            ViewData["FocusPaymentMethodId"] = focusPaymentMethodId;
            var (ok, message, list) = _service.GetMine(CurrentUserId);
            if (!ok)
                TempData["Error"] = message;

            return View(list);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new AddPaymentMethodVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(AddPaymentMethodVM vm, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var (ok, message) = _service.Add(CurrentUserId, vm);
                if (ok)
                {
                    TempData["Success"] = message;

                    // Coming from the booking page: go back to it (local urls only).
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        return LocalRedirect(returnUrl);

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, message);
            }

            // Never send the card number back to the browser.
            ModelState.Remove(nameof(vm.Number));
            vm.Number = string.Empty;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetDefault(int id)
        {
            var (ok, message) = _service.SetDefault(CurrentUserId, id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id)
        {
            var (ok, message) = _service.Deactivate(CurrentUserId, id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TopUp(int id, decimal amount, string? returnUrl = null)
        {
            var (ok, message) = _service.TopUp(CurrentUserId, id, amount);
            TempData[ok ? "Success" : "Error"] = message;

            if (ok && !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction(nameof(Index), new
            {
                returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null
            });
        }
    }
}