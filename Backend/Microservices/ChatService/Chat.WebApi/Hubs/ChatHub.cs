using Chat.Application.DTOs;
using Chat.Applicaton.Interfaces;
using Chat.Domain.Models.Mongo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatRoomService _chatRoomService;
    private readonly IMessageService _messageService;

    public ChatHub(
        IChatRoomService chatRoomService,
        IMessageService messageService)
    {
        _chatRoomService = chatRoomService;
        _messageService = messageService;
    }

    public override async Task OnConnectedAsync()
    {
        var userIdString = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userIdString))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userIdString}");
        }
        await base.OnConnectedAsync();
    }

    public async Task JoinRoom(string chatRoomId)
    {
        var (roomGuid, userGuid) = ParseIds(chatRoomId);
        await EnsureMemberAsync(roomGuid, userGuid);

        await Groups.AddToGroupAsync(Context.ConnectionId, roomGuid.ToString());
        await Clients.Caller.SendAsync("JoinedRoom", roomGuid.ToString());
    }

    public async Task SendTextMessage(string chatRoomId, string text)
    {
        var (roomGuid, userGuid) = ParseIds(chatRoomId);
        var room = await EnsureMemberAsync(roomGuid, userGuid);

        var message = await _messageService.SaveTextMessageAsync(roomGuid, userGuid, text);

        await Clients.Group(roomGuid.ToString()).SendAsync("ReceiveMessage", new
        {
            Id = message.Id,
            ChatRoomId = message.ChatRoomId.ToString(),
            SenderId = message.SenderId.ToString(),
            Text = message.Text,
            CreatedAt = message.SentAt
        });

        var notification = new
        {
            ChatRoomId = roomGuid.ToString(),
            LastMessageText = text,
            LastMessageSenderId = userGuid.ToString(),
            LastMessageDate = message.SentAt,
        };

        foreach (var memberId in room.Members)
        {
            if (memberId == userGuid) continue;
            await Clients.Group($"user_{memberId}").SendAsync("ChatUpdated", notification);
        }
    }

    public async Task<List<object>> GetChatHistory(string chatRoomId)
    {
        var (roomGuid, userGuid) = ParseIds(chatRoomId);
        await EnsureMemberAsync(roomGuid, userGuid);

        return await _messageService.GetChatHistoryForClientAsync(roomGuid);
    }

    private (Guid roomGuid, Guid userGuid) ParseIds(string chatRoomId)
    {
        var userIdString = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userIdString))
            throw new HubException("User is not authenticated.");
        if (!Guid.TryParse(chatRoomId, out Guid roomGuid) || !Guid.TryParse(userIdString, out Guid userGuid))
            throw new HubException("Invalid ID format.");

        return (roomGuid, userGuid);
    }

    private async Task<ChatRoomDto> EnsureMemberAsync(Guid roomGuid, Guid userGuid)
    {
        var room = await _chatRoomService.GetByIdAsync(roomGuid);
        if (room == null)
            throw new HubException("Room not found.");
        if (room.Members == null || !room.Members.Contains(userGuid))
            throw new HubException("Access denied. You are not a member of this chat.");

        return room;
    }
}