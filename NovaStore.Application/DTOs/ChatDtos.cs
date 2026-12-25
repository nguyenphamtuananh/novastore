using System.ComponentModel.DataAnnotations;

namespace NovaStore.Application.DTOs;

public class ChatMessageDto
{
    public int Id { get; set; }
    public bool IsFromBot { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SendChatRequest
{
    [Required(ErrorMessage = "Vui lòng nhập nội dung tin nhắn.")]
    [StringLength(1000, ErrorMessage = "Tin nhắn không được vượt quá 1000 ký tự.")]
    public string Message { get; set; } = string.Empty;
}

public class ChatHistoryResponse
{
    public bool IsAuthenticated { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? DisplayName { get; set; }
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class SendChatResponse
{
    public bool IsSuccess { get; set; }
    public bool SavedToAccount { get; set; }
    public string? Message { get; set; }
    public ChatMessageDto? UserMessage { get; set; }
    public ChatMessageDto? BotMessage { get; set; }
}
