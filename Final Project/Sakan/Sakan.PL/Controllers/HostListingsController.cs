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
        private readonly IHostListingService _listings;

        public HostListingsController(IHostListingService listings) => _listings = listings;

        [HttpGet]
        public IActionResult Edit(int unitId)
        {
            var result = _listings.GetForEdit(unitId, CurrentUserId);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction("Index", "HostProperties");
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(HostListingFormVM model)
        {
            if (!ModelState.IsValid)
            {
                _listings.FillOptions(model, CurrentUserId);
                return View(model);
            }

            var isNewListing = model.ListingId == 0;
            var result = _listings.Save(model, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                _listings.FillOptions(model, CurrentUserId);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return isNewListing
                ? RedirectToAction(nameof(Prices), new { listingId = result.Data })
                : RedirectToAction(nameof(Edit), new { unitId = model.RentalUnitId });
        }

        [HttpGet]
        public IActionResult Prices(int listingId)
        {
            var result = _listings.GetPrices(listingId, CurrentUserId);
            if (!result.Success || result.Data == null)
                return ListingError(result.Message);
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SavePrice(int listingId, string period, decimal price)
        {
            var result = _listings.SavePrice(listingId, period, price, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Prices), new { listingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeletePrice(int listingId, int priceId)
        {
            var result = _listings.DeletePrice(listingId, priceId, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Prices), new { listingId });
        }

        [HttpGet]
        public IActionResult Images(int listingId)
        {
            var result = _listings.GetImages(listingId, CurrentUserId);
            if (!result.Success || result.Data == null)
                return ListingError(result.Message);
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Upload(int listingId, List<IFormFile>? files)
        {
            var streams = new List<Stream>();
            try
            {
                var uploads = (files ?? new List<IFormFile>()).Where(file => file.Length > 0).Select(file =>
                {
                    var stream = file.OpenReadStream();
                    streams.Add(stream);
                    return new UploadFileVM { FileName = file.FileName, Length = file.Length, Content = stream };
                }).ToList();

                var result = _listings.AddImages(listingId, uploads, CurrentUserId);
                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            finally
            {
                foreach (var stream in streams)
                    stream.Dispose();
            }

            return RedirectToAction(nameof(Images), new { listingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetPrimary(int listingId, int imageId)
        {
            var result = _listings.SetPrimary(listingId, imageId, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Images), new { listingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Move(int listingId, int imageId, bool up)
        {
            var result = _listings.MoveImage(listingId, imageId, up, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Images), new { listingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteImage(int listingId, int imageId)
        {
            var result = _listings.DeleteImage(listingId, imageId, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Images), new { listingId });
        }

        [HttpGet]
        public IActionResult Review(int listingId)
        {
            var result = _listings.GetReview(listingId, CurrentUserId);
            if (!result.Success || result.Data == null)
                return ListingError(result.Message);
            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Publish(int listingId)
        {
            var result = _listings.Publish(listingId, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Review), new { listingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unpublish(int listingId)
        {
            var result = _listings.Unpublish(listingId, CurrentUserId);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Review), new { listingId });
        }

        private IActionResult ListingError(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction("Index", "HostProperties");
        }
    }
}
