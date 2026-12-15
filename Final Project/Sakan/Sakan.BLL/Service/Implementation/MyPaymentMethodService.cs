using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.PaymentMethod;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class MyPaymentMethodService : IMyPaymentMethodService
    {
        private const decimal StartingBalance = 50000m;
        private const decimal MaxTopUp = 100000m;
        private const decimal MaxBalance = 100000m;
        private const int MaxActiveMethods = 5;

        private readonly IPaymentMethodRepo _repo;

        public MyPaymentMethodService(IPaymentMethodRepo repo)
        {
            _repo = repo;
        }

        public (bool Success, string Message, List<PaymentMethodVM> Data) GetMine(string userId)
        {
            var (ok, message, list) = _repo.GetByUser(userId, true);
            if (!ok)
                return (false, message, new List<PaymentMethodVM>());

            return (true, "", list.Select(ToVM).ToList());
        }

        public (bool Success, string Message) Add(string userId, AddPaymentMethodVM vm)
        {
            var digits = new string((vm.Number ?? "").Where(char.IsDigit).ToArray());

            string brand;
            int? month = null;
            int? year = null;

            if (vm.MethodType == "Card")
            {
                if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
                    return (false, "The card number is not valid.");

                if (vm.ExpiryMonth is null || vm.ExpiryYear is null)
                    return (false, "Please enter the expiry date.");

                if (vm.ExpiryMonth < 1 || vm.ExpiryMonth > 12)
                    return (false, "The expiry month is not valid.");

                if (IsExpired(vm.ExpiryMonth.Value, vm.ExpiryYear.Value))
                    return (false, "This card has expired.");

                month = vm.ExpiryMonth;
                year = vm.ExpiryYear;
                brand = DetectBrand(digits);
            }
            else if (vm.MethodType == "Wallet")
            {
                var validPrefix = digits.StartsWith("010") || digits.StartsWith("011")
                                  || digits.StartsWith("012") || digits.StartsWith("015");

                if (digits.Length != 11 || !validPrefix)
                    return (false, "Enter a valid wallet mobile number, for example 01012345678.");

                brand = "Wallet";
            }
            else
            {
                return (false, "Please choose a valid type.");
            }

            var (listOk, listMessage, existing) = _repo.GetByUser(userId, true);
            if (!listOk)
                return (false, listMessage);

            if (existing.Count >= MaxActiveMethods)
                return (false, "You can keep up to " + MaxActiveMethods + " payment methods. Remove one first.");

            var last4 = digits.Substring(digits.Length - 4);
            if (existing.Any(x => x.Last4 == last4 && x.Brand == brand && x.ExpiryMonth == month && x.ExpiryYear == year))
                return (false, "This payment method is already saved.");

            var method = new PaymentMethod
            {
                UserId = userId,
                MethodType = vm.MethodType == "Wallet" ? MethodType.Wallet : MethodType.Card,
                Brand = brand,
                Last4 = last4,
                ExpiryMonth = month,
                ExpiryYear = year,
                IsActive = true,
                IsDefault = existing.Count == 0,   // the first one is the default
                Balance = StartingBalance
            };

            var result = _repo.Add(method);
            return result.Success ? (true, "Payment method added.") : result;
        }

        public (bool Success, string Message) SetDefault(string userId, int id)
        {
            var result = _repo.SetDefault(userId, id);
            return result.Success ? (true, "Default payment method updated.") : result;
        }

        public (bool Success, string Message) Deactivate(string userId, int id)
        {
            var (found, _, method) = _repo.GetById(id);
            if (!found || method == null || method.UserId != userId)
                return (false, "Payment method not found.");

            if (!method.IsActive)
                return (false, "This payment method was already removed.");

            var wasDefault = method.IsDefault;
            method.IsActive = false;
            method.IsDefault = false;

            var updated = _repo.Update(method);
            if (!updated.Success)
                return updated;

            // The newest active method becomes the default, so the user always has one.
            if (wasDefault)
            {
                var (listOk, _, active) = _repo.GetByUser(userId, true);
                var next = listOk ? active.OrderByDescending(m => m.Id).FirstOrDefault() : null;
                if (next != null)
                    _repo.SetDefault(userId, next.Id);
            }

            return (true, "Payment method removed.");
        }

        public (bool Success, string Message) TopUp(string userId, int id, decimal amount)
        {
            if (amount <= 0 || amount > MaxTopUp)
                return (false, "Choose an amount between 1 and 100,000 EGP.");

            var (found, _, method) = _repo.GetById(id);
            if (!found || method == null || method.UserId != userId || !method.IsActive)
                return (false, "Payment method not found.");

            return _repo.AdjustBalance(id, amount, MaxBalance);
        }

        private static PaymentMethodVM ToVM(PaymentMethod m)
        {
            var brand = string.IsNullOrWhiteSpace(m.Brand) ? m.MethodType.ToString() : m.Brand;
            var hasExpiry = m.ExpiryMonth.HasValue && m.ExpiryYear.HasValue;

            return new PaymentMethodVM
            {
                Id = m.Id,
                MethodType = m.MethodType.ToString(),
                Brand = brand,
                Last4 = m.Last4,
                Title = brand + " \u2022\u2022\u2022\u2022 " + m.Last4,
                Expiry = hasExpiry ? $"{m.ExpiryMonth:00}/{m.ExpiryYear % 100:00}" : "-",
                IsDefault = m.IsDefault,
                IsExpired = hasExpiry && IsExpired(m.ExpiryMonth!.Value, m.ExpiryYear!.Value),
                Balance = m.Balance
            };
        }

        private static bool IsExpired(int month, int year)
        {
            var now = DateTime.UtcNow;
            return year < now.Year || (year == now.Year && month < now.Month);
        }

        private static string DetectBrand(string digits)
        {
            if (digits.StartsWith("507803"))
                return "Meeza";

            if (digits.StartsWith("4"))
                return "Visa";

            var firstTwo = int.Parse(digits.Substring(0, 2));
            var firstFour = int.Parse(digits.Substring(0, 4));
            if ((firstTwo >= 51 && firstTwo <= 55) || (firstFour >= 2221 && firstFour <= 2720))
                return "Mastercard";

            return "Card";
        }

        private static bool PassesLuhn(string digits)
        {
            var sum = 0;
            var alternate = false;

            for (var i = digits.Length - 1; i >= 0; i--)
            {
                var n = digits[i] - '0';
                if (alternate)
                {
                    n *= 2;
                    if (n > 9) n -= 9;
                }

                sum += n;
                alternate = !alternate;
            }

            return sum % 10 == 0;
        }
    }
}