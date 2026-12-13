using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostUnitsController : UserBaseController
    {
        private readonly IHostHostingService _hosting;
        public HostUnitsController(IHostHostingService hosting) => _hosting = hosting;

        [HttpGet]
        public IActionResult Create(int propertyId)
        {
            var property = _hosting.GetProperty(CurrentUserId, propertyId);
            if (!property.Success || property.Data == null)
            {
                TempData["Error"] = property.Message;
                return RedirectToAction("Index", "HostProperties");
            }
            return View(new HostUnitVM { PropertyId = propertyId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(HostUnitVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _hosting.SaveUnit(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success
                ? RedirectToAction("Details", "HostProperties", new { id = vm.PropertyId })
                : View(vm);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _hosting.GetUnit(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction("Index", "HostProperties");
            }
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostUnitVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _hosting.SaveUnit(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success
                ? RedirectToAction("Details", "HostProperties", new { id = vm.PropertyId })
                : View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id, int propertyId)
        {
            var result = _hosting.DeactivateUnit(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction("Details", "HostProperties", new { id = propertyId });
        }
    }
}
