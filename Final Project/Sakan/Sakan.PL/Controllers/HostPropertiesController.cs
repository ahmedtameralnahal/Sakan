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
        private readonly IHostHostingService _hosting;
        public HostPropertiesController(IHostHostingService hosting) => _hosting = hosting;

        public IActionResult Index()
        {
            var result = _hosting.GetProperties(CurrentUserId);
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Create() => View(new HostPropertyVM());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(HostPropertyVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _hosting.SaveProperty(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success ? RedirectToAction(nameof(Index)) : View(vm);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _hosting.GetProperty(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostPropertyVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _hosting.SaveProperty(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success ? RedirectToAction(nameof(Index)) : View(vm);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _hosting.GetProperty(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            var units = _hosting.GetUnits(CurrentUserId, id);
            ViewBag.Units = units.Data;
            var listingIds = new Dictionary<int, int>();
            foreach (var unit in units.Data)
            {
                var listing = _hosting.GetListingIdByUnit(CurrentUserId, unit.Id);
                if (listing.Success && listing.ListingId.HasValue)
                    listingIds[unit.Id] = listing.ListingId.Value;
            }
            ViewBag.ListingIds = listingIds;
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id)
        {
            var result = _hosting.DeactivateProperty(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
