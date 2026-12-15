using Sakan.BLL.ModelVM;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IMessageService
    {
        Task<int> GetUnreadCount(string userId);
        Task<(bool Success, string Message, List<ConversationCardVM>? Data)> GetConversations(string userId);
        Task<(bool Success, string Message, MessageThreadVM? Data)> GetThread(string userId, int bookingId);
        Task<(bool Success, string Message)> MarkRead(string userId, int bookingId);
        Task<(bool Success, string Message)> Send(string userId, int bookingId, string content);
    }
}