using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Controllers
{
    public class ReportsController : UserBaseController
    {
        private readonly IUserTrustService _trust;
        public ReportsController(IUserTrustService trust) => _trust = trust;

        [HttpGet]
        public IActionResult Index()
        {
            var result = _trust.GetMine(CurrentUserId);
            if (!result.Success) TempData["Error"] = result.Message;
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var result = _trust.GetDetails(CurrentUserId, id);
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult NewIssue(int bookingId) => View(new NewIssueVM { BookingId = bookingId });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult NewIssue(NewIssueVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _trust.CreateIssue(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success ? RedirectToAction(nameof(Index)) : View(vm);
        }

        [HttpGet]
        public IActionResult NewClaim(int bookingId) => View(new NewDamageClaimVM { BookingId = bookingId });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult NewClaim(NewDamageClaimVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var result = _trust.CreateDamageClaim(CurrentUserId, vm);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return result.Success ? RedirectToAction(nameof(Index)) : View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Respond(int id, string response)
        {
            var result = _trust.Respond(CurrentUserId, id, response);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEvidence(int id, IFormFile? evidence)
        {
            if (evidence == null || evidence.Length == 0)
            {
                TempData["Error"] = "Choose evidence to upload.";
                return RedirectToAction(nameof(Details), new { id });
            }
            await using var stream = evidence.OpenReadStream();
            var result = _trust.AddEvidence(CurrentUserId, id, stream, evidence.FileName, evidence.Length);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public IActionResult Evidence(int id)
        {
            var result = _trust.OpenEvidence(CurrentUserId, id);
            if (!result.Success || result.Data == null) return NotFound();
            Response.Headers["Cache-Control"] = "private, no-store";
            return File(result.Data, result.ContentType, result.FileName);
        }
    }
}
