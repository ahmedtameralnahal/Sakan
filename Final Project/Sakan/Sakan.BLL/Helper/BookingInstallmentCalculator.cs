using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Helper
{
    public static class BookingInstallmentCalculator
    {
        public static List<BookingInstallment> CreateMonthlyPlan(
            int bookingId, decimal totalRentalAmount, DateTime checkInCairo, DateTime checkOutCairo, DateTime firstDueAtUtc)
        {
            var start = DateTime.SpecifyKind(checkInCairo.Date, DateTimeKind.Unspecified);
            var end = DateTime.SpecifyKind(checkOutCairo.Date, DateTimeKind.Unspecified);
            if (end <= start.AddMonths(1))
                return new List<BookingInstallment>();

            var boundaries = new List<DateTime> { start };
            for (var month = 1; start.AddMonths(month) < end; month++)
                boundaries.Add(start.AddMonths(month));

            var count = boundaries.Count;
            var regularAmount = Math.Round(totalRentalAmount / count, 2, MidpointRounding.AwayFromZero);
            var installments = new List<BookingInstallment>(count);
            decimal allocated = 0;

            for (var i = 0; i < count; i++)
            {
                var amount = i == count - 1 ? totalRentalAmount - allocated : regularAmount;
                allocated += amount;
                installments.Add(new BookingInstallment
                {
                    BookingId = bookingId,
                    Number = i + 1,
                    Amount = amount,
                    DueAt = i == 0 ? firstDueAtUtc : EgyptTime.ToUtc(boundaries[i]),
                    Status = BookingInstallmentStatus.Pending
                });
            }

            return installments;
        }

        public static decimal FirstInstallmentAmount(decimal totalRentalAmount, DateTime checkInCairo, DateTime checkOutCairo)
        {
            var plan = CreateMonthlyPlan(0, totalRentalAmount, checkInCairo, checkOutCairo, DateTime.UtcNow);
            return plan.Count == 0 ? totalRentalAmount : plan[0].Amount;
        }
    }
}
