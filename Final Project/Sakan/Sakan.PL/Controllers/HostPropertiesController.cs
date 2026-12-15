using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostPropertiesController : UserBaseController
    {
        private readonly IHostPropertyService _properties;

        public HostPropertiesController(IHostPropertyService properties) => _properties = properties;

        [HttpGet]
        public IActionResult Index(int page = 1)
        {
            var result = _properties.GetList(CurrentUserId, page);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return View(new HostPropertyListVM());
            }

            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var result = _properties.GetForCreate();
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(HostPropertyFormVM model)
        {
            if (!ModelState.IsValid)
            {
                _properties.FillOptions(model, CurrentUserId);
                return View(model);
            }

            var result = _properties.Create(model, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                _properties.FillOptions(model, CurrentUserId);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Details), new { id = result.Data });
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _properties.GetForEdit(id, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostPropertyFormVM model)
        {
            if (!ModelState.IsValid)
            {
                _properties.FillOptions(model, CurrentUserId);
                return View(model);
            }

            var result = _properties.Update(model, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                _properties.FillOptions(model, CurrentUserId);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _properties.GetDetails(id, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetActive(int id, bool isActive)
        {
            var result = _properties.SetActive(id, isActive, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
