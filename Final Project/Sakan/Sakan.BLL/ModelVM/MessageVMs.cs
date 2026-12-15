using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.ModelVM
{
    public class ConversationCardVM
    {
        public int BookingId { get; set; }
        public bool IsHost { get; set; }
        public BookingStatus BookingStatus { get; set; }
        public bool IsOpen => BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn;
        public string ListingTitle { get; set; } = string.Empty;
        public string OtherPartyName { get; set; } = string.Empty;
        public string? LastMessage { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public int UnreadCount { get; set; }
    }

    public class MessageItemVM
    {
        public int Id { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }
    }

    public class MessageThreadVM
    {
        public int BookingId { get; set; }
        public bool IsHost { get; set; }
        public BookingStatus BookingStatus { get; set; }
        public bool IsOpen => BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn;
        public string ListingTitle { get; set; } = string.Empty;
        public string OtherPartyName { get; set; } = string.Empty;
        public string? ExactAddress { get; set; }
        public List<MessageItemVM> Messages { get; set; } = new();
    }
}