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
        private readonly IHostUnitService _units;

        public HostUnitsController(IHostUnitService units) => _units = units;

        [HttpGet]
        public IActionResult Create(int propertyId)
        {
            var result = _units.GetForCreate(propertyId, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction("Index", "HostProperties");
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(HostUnitFormVM model)
        {
            if (!ModelState.IsValid)
            {
                _units.FillOptions(model, CurrentUserId);
                return View(model);
            }

            var result = _units.Create(model, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                _units.FillOptions(model, CurrentUserId);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Details", "HostProperties", new { id = model.PropertyId });
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _units.GetForEdit(id, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction("Index", "HostProperties");
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostUnitFormVM model)
        {
            if (!ModelState.IsValid)
            {
                _units.FillOptions(model, CurrentUserId);
                return View(model);
            }

            var result = _units.Update(model, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                _units.FillOptions(model, CurrentUserId);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Details", "HostProperties", new { id = model.PropertyId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetActive(int id, int propertyId, bool isActive)
        {
            var result = _units.SetActive(id, isActive, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction("Details", "HostProperties", new { id = propertyId });
        }
    }
}
