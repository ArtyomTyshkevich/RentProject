using Chat.Domain.Models.Mongo;
using Chat.Domain.Models.Mongo.Base;

namespace Chat.Applicaton.Interfaces
{
    public interface IMessageService
    {
        Task<List<MessageBase>> GetChatHistoryAsync(Guid chatRoomId, int limit = 50);
        Task<List<object>> GetChatHistoryForClientAsync(Guid chatRoomId, int limit = 50);
        Task<TextMessage> SaveTextMessageAsync(Guid chatRoomId, Guid senderId, string text);
    }
}