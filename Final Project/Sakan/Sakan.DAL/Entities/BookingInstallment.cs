using Sakan.DAL.Enums.Booking;

namespace Sakan.DAL.Entities
{
    public class BookingInstallment
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int Number { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueAt { get; set; }
        public BookingInstallmentStatus Status { get; set; }
        public DateTime? GraceEndsAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public int? HostPayoutId { get; set; }

        public Booking Booking { get; set; } = null!;
        public HostPayout? HostPayout { get; set; }
    }
}
