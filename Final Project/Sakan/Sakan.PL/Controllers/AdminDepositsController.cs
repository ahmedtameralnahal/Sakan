using Microsoft.AspNetCore.Mvc;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.PL.Controllers
{
    public class AdminDepositsController : AdminBaseController
    {
        private readonly IDepositService _deposits;
        private readonly ITransactionManager _transactions;

        public AdminDepositsController(IDepositService deposits, ITransactionManager transactions)
        {
            _deposits = deposits;
            _transactions = transactions;
        }

        public async Task<IActionResult> Index(string? status, int page = 1)
            => View(await _deposits.GetIndexAsync(status, page));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Release(int id)
        {
            using var transaction = _transactions.Begin();
            var result = await _deposits.ReleaseAsync(id, AdminId);
            if (result.Success)
                transaction.Commit();
            else
                transaction.Rollback();

            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
