using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;

namespace Sakan.BLL.Service.Implementation
{
    internal class MessageService : IMessageService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConversationService _conversations;
        private readonly IAddressService _address;

        public MessageService(ApplicationDbContext context, IConversationService conversations, IAddressService address)
        {
            _context = context;
            _conversations = conversations;
            _address = address;
        }

        public Task<int> GetUnreadCount(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Task.FromResult(0);

            return _context.Messages.CountAsync(m => !m.IsRead
                && m.SenderId != userId
                && (m.Conversation.Booking.GuestId == userId
                    || m.Conversation.Booking.Listing.RentalUnit.Property.HostId == userId));
        }

        public async Task<(bool Success, string Message, List<ConversationCardVM>? Data)> GetConversations(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User id is required", null);

            var conversations = await _context.Conversations
                .AsNoTracking()
                .Include(c => c.Messages)
                .Include(c => c.Booking).ThenInclude(b => b.Guest)
                .Include(c => c.Booking).ThenInclude(b => b.Listing)
                    .ThenInclude(l => l.RentalUnit)
                    .ThenInclude(u => u.Property)
                    .ThenInclude(p => p.Host)
                .Where(c => c.Booking.GuestId == userId
                         || c.Booking.Listing.RentalUnit.Property.HostId == userId)
                .ToListAsync();

            var items = conversations
                .Select(c =>
                {
                    var isHost = c.Booking.Listing.RentalUnit.Property.HostId == userId;
                    var other = isHost ? c.Booking.Guest : c.Booking.Listing.RentalUnit.Property.Host;
                    var last = c.Messages.OrderByDescending(m => m.SentAt).FirstOrDefault();

                    return new ConversationCardVM
                    {
                        BookingId = c.BookingId,
                        IsHost = isHost,
                        BookingStatus = c.Booking.Status,
                        ListingTitle = c.Booking.Listing.Title,
                        OtherPartyName = NameOf(other),
                        LastMessage = last?.Content,
                        LastMessageAt = last?.SentAt,
                        UnreadCount = c.Messages.Count(m => !m.IsRead && m.SenderId != userId)
                    };
                })
                .OrderByDescending(i => i.LastMessageAt ?? DateTime.MinValue)
                .ToList();

            return (true, "OK", items);
        }

        public async Task<(bool Success, string Message, MessageThreadVM? Data)> GetThread(string userId, int bookingId)
        {
            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.Host)
                .Include(b => b.Conversation).ThenInclude(c => c.Messages)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return (false, "Booking not found", null);

            var isHost = booking.Listing.RentalUnit.Property.HostId == userId;
            if (booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking", null);

            var other = isHost ? booking.Guest : booking.Listing.RentalUnit.Property.Host;

            var vm = new MessageThreadVM
            {
                BookingId = booking.Id,
                IsHost = isHost,
                BookingStatus = booking.Status,
                ListingTitle = booking.Listing.Title,
                OtherPartyName = NameOf(other),
                Messages = (booking.Conversation?.Messages ?? new List<Message>())
                    .OrderBy(m => m.SentAt)
                    .Select(m => new MessageItemVM
                    {
                        Id = m.Id,
                        SenderName = m.SenderId == userId ? "You" : NameOf(other),
                        Content = m.Content,
                        SentAt = m.SentAt,
                        IsMine = m.SenderId == userId
                    })
                    .ToList()
            };

            if (CanSeeExactAddress(booking.Status))
            {
                var (ok, _, address) = _address.GetExactAddress(booking.Listing.RentalUnit.PropertyId);
                if (ok && address != null)
                    vm.ExactAddress = FormatAddress(address);
            }

            return (true, "OK", vm);
        }

        public async Task<(bool Success, string Message)> MarkRead(string userId, int bookingId)
        {
            var conversation = await _context.Conversations
                .Include(c => c.Booking).ThenInclude(b => b.Listing)
                    .ThenInclude(l => l.RentalUnit)
                    .ThenInclude(u => u.Property)
                .FirstOrDefaultAsync(c => c.BookingId == bookingId);

            if (conversation == null)
                return (true, "OK");

            var isHost = conversation.Booking.Listing.RentalUnit.Property.HostId == userId;
            if (conversation.Booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking");

            var unread = await _context.Messages
                .Where(m => m.ConversationId == conversation.Id && !m.IsRead && m.SenderId != userId)
                .ToListAsync();

            if (unread.Count == 0)
                return (true, "OK");

            foreach (var m in unread)
                m.IsRead = true;

            await _context.SaveChangesAsync();
            return (true, "OK");
        }

        public async Task<(bool Success, string Message)> Send(string userId, int bookingId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return (false, "Write a message first");

            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return (false, "Booking not found");

            var isHost = booking.Listing.RentalUnit.Property.HostId == userId;
            if (booking.GuestId != userId && !isHost)
                return (false, "You are not part of this booking");

            if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn))
                return (false, "Messaging is closed because this booking has ended.");

            var (created, message, conversationId) = await _conversations.CreateForBooking(bookingId);
            if (!created || !conversationId.HasValue)
                return (false, message);

            _context.Messages.Add(new Message
            {
                ConversationId = conversationId.Value,
                SenderId = userId,
                Content = content.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            });

            await _context.SaveChangesAsync();
            return (true, "Sent");
        }

        private static bool CanSeeExactAddress(BookingStatus status)
            => status == BookingStatus.Confirmed
            || status == BookingStatus.CheckedIn
            || status == BookingStatus.Completed;

        private static string NameOf(ApplicationUser? user)
        {
            if (user == null) return string.Empty;
            return string.IsNullOrWhiteSpace(user.DisplayName) ? user.FullName : user.DisplayName;
        }

        private static string FormatAddress(ExactAddressVM address)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(address.Street))
                parts.Add(address.BuildingNumber + " " + address.Street);
            if (!string.IsNullOrWhiteSpace(address.District)) parts.Add(address.District);
            if (!string.IsNullOrWhiteSpace(address.City)) parts.Add(address.City);
            if (!string.IsNullOrWhiteSpace(address.Governorate)) parts.Add(address.Governorate);
            if (!string.IsNullOrWhiteSpace(address.ApartmentNumber)) parts.Add("Apt " + address.ApartmentNumber);
            return string.Join(", ", parts);
        }
    }
}
