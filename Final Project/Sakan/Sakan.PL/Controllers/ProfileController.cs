using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class ProfileController : UserBaseController
    {
        private readonly IProfileService _service;
        private readonly IUserProfileService _profiles;
        private readonly IFileStorageService _files;

        public ProfileController(IProfileService service, IUserProfileService profiles, IFileStorageService files)
        {
            _service = service;
            _profiles = profiles;
            _files = files;
        }

        public async Task<IActionResult> Index()
        {
            var (ok, message, vm) = await _service.GetMine(CurrentUserId);
            if (!ok || vm == null)
            {
                TempData["Error"] = message;
                return RedirectToAction("Index", "Home");
            }

            return View(vm);
        }

        [HttpGet]
        public IActionResult Edit()
        {
            var (ok, message, vm) = _service.GetForEdit(CurrentUserId);
            if (!ok || vm == null)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileVM vm, IFormFile? photo)
        {
            // These two are not posted by the form, so they are loaded again for the page.
            var (_, _, current) = _service.GetForEdit(CurrentUserId);
            vm.UserId = CurrentUserId;
            vm.IsVerified = current?.IsVerified ?? false;
            vm.HasPhoto = current?.HasPhoto ?? false;

            if (!ModelState.IsValid)
                return View(vm);

            var (ok, message) = await _service.Update(CurrentUserId, vm);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(vm);
            }

            if (photo != null && photo.Length > 0)
            {
                using var stream = photo.OpenReadStream();
                var (photoOk, photoMessage) = _service.SetPhoto(CurrentUserId, stream, photo.FileName, photo.Length);
                if (!photoOk)
                    message += " The photo was not changed: " + photoMessage;
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemovePhoto()
        {
            var (ok, message) = _service.RemovePhoto(CurrentUserId);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Edit));
        }

        // Public: the photo of a user (shown on profiles and, later, on listings).
        [AllowAnonymous]
        public IActionResult Photo(string id)
        {
            var (found, _, key) = _service.GetPhotoKey(id);
            if (!found)
                return NotFound();

            var (opened, _, stream) = _files.Open(key);
            if (!opened || stream == null)
                return NotFound();

            Response.Headers["Cache-Control"] = "public, max-age=300";
            return File(stream, FileTypeHelper.GetContentType(key));
        }

        // Public: what everybody may know about a user.
        [AllowAnonymous]
        public async Task<IActionResult> Public(string id)
        {
            var (ok, _, vm) = await _profiles.GetPublicProfile(id);
            if (!ok || vm == null)
                return NotFound();

            return View(vm);
        }

    }
}