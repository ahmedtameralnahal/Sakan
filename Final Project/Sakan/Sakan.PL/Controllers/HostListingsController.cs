using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Host)]
    public class HostListingsController : UserBaseController
    {
        private readonly IHostHostingService _hosting;
        public HostListingsController(IHostHostingService hosting) => _hosting = hosting;

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var result = _hosting.GetListing(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction("Index", "HostProperties");
            }
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostListingVM vm)
        {
            var result = _hosting.SaveListing(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id = vm.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SavePrice(int id, HostListingPriceVM vm)
        {
            var result = _hosting.SavePrice(CurrentUserId, id, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Images(int id, IFormFile? photo)
        {
            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Choose an image.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            await using var stream = photo.OpenReadStream();
            var result = _hosting.AddImage(CurrentUserId, id, stream, photo.FileName, photo.Length);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetPrimary(int id, int imageId)
        {
            var result = _hosting.SetPrimaryImage(CurrentUserId, id, imageId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteImage(int id, int imageId)
        {
            var result = _hosting.DeleteImage(CurrentUserId, id, imageId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Publish(int id)
        {
            var result = _hosting.Publish(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unpublish(int id)
        {
            var result = _hosting.Unpublish(CurrentUserId, id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }
    }
}
