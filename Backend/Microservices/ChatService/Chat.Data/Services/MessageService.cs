using Chat.Applicaton.Interfaces;
using Chat.Domain.Models.Mongo;
using Chat.Domain.Models.Mongo.Base;
using MongoDB.Driver;


namespace Chat.Data
{
    public class MessageService : IMessageService
    {
        private readonly IMongoCollection<MessageBase> _messagesCollection;

        public MessageService(IMongoDatabase database)
        {
            _messagesCollection = database.GetCollection<MessageBase>("Messages");
        }

        public async Task<TextMessage> SaveTextMessageAsync(Guid chatRoomId, Guid senderId, string text)
        {
            var message = new TextMessage
            {
                ChatRoomId = chatRoomId,
                SenderId = senderId,
                Text = text,
                SentAt = DateTime.UtcNow
            };

            await _messagesCollection.InsertOneAsync(message);
            return message;
        }

        public async Task<List<MessageBase>> GetChatHistoryAsync(Guid chatRoomId, int limit = 50)
        {
            return await _messagesCollection
                .Find(m => m.ChatRoomId == chatRoomId)
                .SortBy(m => m.SentAt)
                .Limit(limit)
                .ToListAsync();
        }

        public async Task<List<object>> GetChatHistoryForClientAsync(Guid chatRoomId, int limit = 50)
        {
            var messages = await GetChatHistoryAsync(chatRoomId, limit);

            return messages.Select(m =>
            {
                string textContent = m switch
                {
                    TextMessage textMsg => textMsg.Text,
                    MediaMessage mediaMsg => $"[Media: {mediaMsg.MediaType}] {mediaMsg.Url}",
                    SystemMessage sysMsg => sysMsg.SystemText,
                    _ => "Unknown message type"
                };

                return (object)new
                {
                    Id = m.Id,
                    ChatRoomId = m.ChatRoomId.ToString(),
                    SenderId = m.SenderId.ToString(),
                    Text = textContent,
                    CreatedAt = m.SentAt,
                    Type = m.GetType().Name
                };
            }).ToList();
        }
    }
}