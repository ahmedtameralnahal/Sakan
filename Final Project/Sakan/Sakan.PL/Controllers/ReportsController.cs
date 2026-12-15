using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Guest + "," + Roles.Host)]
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

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            if (result.Data == null)
            {
                return RedirectToAction(nameof(Index));
            }

            result.Data.IsHostView = User.IsInRole(Roles.Host);
            return View(result.Data);
        }

        [HttpGet]
        public IActionResult NewIssue(int bookingId) => View(new NewIssueVM { BookingId = bookingId });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewIssue(NewIssueVM vm, IFormFile? evidence)
        {
            if (!ModelState.IsValid) return View(vm);

            var result = _trust.CreateIssue(CurrentUserId, vm);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(vm);
            }

            if (evidence != null && evidence.Length > 0)
            {
                var mine = _trust.GetMine(CurrentUserId);
                var issue = mine.Data?.FirstOrDefault(d => d.BookingId == vm.BookingId && d.Type == DisputeType.CheckInIssue);

                if (issue != null)
                {
                    await using var stream = evidence.OpenReadStream();
                    var upload = _trust.AddEvidence(CurrentUserId, issue.Id, stream, evidence.FileName, evidence.Length);

                    if (!upload.Success)
                    {
                        TempData["Error"] = upload.Message;
                        return RedirectToAction(nameof(Details), new { id = issue.Id });
                    }
                }
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public IActionResult NewClaim(int bookingId) => View(new NewDamageClaimVM { BookingId = bookingId });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewClaim(NewDamageClaimVM vm, IFormFile? evidence)
        {
            if (!ModelState.IsValid) return View(vm);

            if (evidence == null)
            {
                ModelState.AddModelError(string.Empty, "Evidence is required for a damage claim.");
                return View(vm);
            }

            if (evidence.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "The evidence file is empty.");
                return View(vm);
            }

            var result = _trust.CreateDamageClaim(CurrentUserId, vm);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
                return View(vm);
            }

            var mine = _trust.GetMine(CurrentUserId);
            var claim = mine.Data?.FirstOrDefault(d => d.BookingId == vm.BookingId && d.Type == DisputeType.DamageClaim);

            if (claim != null)
            {
                await using var stream = evidence.OpenReadStream();
                var upload = _trust.AddEvidence(CurrentUserId, claim.Id, stream, evidence.FileName, evidence.Length);

                if (!upload.Success)
                {
                    TempData["Error"] = upload.Message;
                    return RedirectToAction(nameof(Details), new { id = claim.Id });
                }
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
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
            if (evidence == null)
            {
                TempData["Error"] = "Choose evidence to upload.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (evidence.Length == 0)
            {
                TempData["Error"] = "The evidence file is empty.";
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

            if (!result.Success)
            {
                return NotFound();
            }

            if (result.Data == null)
            {
                return NotFound();
            }

            Response.Headers["Cache-Control"] = "private, no-store";
            return File(result.Data, result.ContentType, result.FileName);
        }
    }
}