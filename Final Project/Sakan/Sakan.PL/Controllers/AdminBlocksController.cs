using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Enums.AvailabilityBlock;

namespace Sakan.PL.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminBlocksController : AdminBaseController
    {
        private readonly IBlockManagementService _blockManagementService;
        private const int DefaultPageSize = 10;

        public AdminBlocksController(IBlockManagementService blockManagementService)
        {
            _blockManagementService = blockManagementService;
        }

        [HttpGet]
        public IActionResult Index(int? rentalUnitId, BlockType? blockType, int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = DefaultPageSize;

            var result = _blockManagementService.Search(rentalUnitId, blockType, page, pageSize);
            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            ViewBag.RentalUnitId = rentalUnitId;
            ViewBag.BlockType = blockType;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = result.TotalCount;

            return View(result.Data ?? new List<BlockListItemVM>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(int rentalUnitId, DateTime startCairo, DateTime endCairo, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Reason is required.";
                return RedirectToAction(nameof(Index), new { rentalUnitId });
            }

            if (startCairo == DateTime.MinValue || endCairo == DateTime.MinValue || endCairo <= startCairo)
            {
                TempData["Error"] = "End date must be after start date.";
                return RedirectToAction(nameof(Index), new { rentalUnitId });
            }

            var startUtc = EgyptTime.ToUtc(startCairo);
            var endUtc = EgyptTime.ToUtc(endCairo);
            if (endUtc <= startUtc)
            {
                TempData["Error"] = "End date must be after start date.";
                return RedirectToAction(nameof(Index), new { rentalUnitId });
            }

            var result = _blockManagementService.AddManualBlock(rentalUnitId, startUtc, endUtc, reason.Trim(), AdminId);
            if (result.Success)
            {
                TempData["Success"] = string.IsNullOrWhiteSpace(result.Message) ? "Block added successfully." : result.Message;
            }
            else
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Failed to add block." : result.Message;
            }

            return RedirectToAction(nameof(Index), new { rentalUnitId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id, int? rentalUnitId)
        {
            var result = _blockManagementService.RemoveManualBlock(id, AdminId);
            if (result.Success)
            {
                TempData["Success"] = string.IsNullOrWhiteSpace(result.Message) ? "Block removed successfully." : result.Message;
            }
            else
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(result.Message) ? "Failed to remove block." : result.Message;
            }

            return RedirectToAction(nameof(Index), new { rentalUnitId });
        }
    }
}