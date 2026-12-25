using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;

namespace NovaStore.Web.Controllers;

public class ChatController(IChatService chatService) : Controller
{
    [HttpGet("/chat/history")]
    public async Task<IActionResult> History(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";

        if (User.Identity?.IsAuthenticated == true && GetCurrentUserId() is int uid && uid > 0)
        {
            var messages = await chatService.GetHistoryAsync(uid, 60, ct);
            return Ok(new ChatHistoryResponse
            {
                IsAuthenticated = true,
                UserId = uid,
                Username = User.Identity.Name,
                DisplayName = User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity.Name,
                Messages = messages
            });
        }

        return Ok(new ChatHistoryResponse
        {
            IsAuthenticated = false,
            Messages = []
        });
    }

    [HttpPost("/chat/send")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("chat")]
    public async Task<IActionResult> Send([FromBody] SendChatRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var err = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Nội dung tin nhắn không hợp lệ.";
            return BadRequest(new SendChatResponse
            {
                IsSuccess = false,
                SavedToAccount = false,
                Message = err
            });
        }

        int? uid = User.Identity?.IsAuthenticated == true && GetCurrentUserId() is int id && id > 0 ? id : null;
        var result = await chatService.SendMessageAsync(uid, request.Message, ct);
        if (!result.IsSuccess)
            return BadRequest(result);

        return Ok(result);
    }

    [Authorize]
    [HttpPost("/chat/clear")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("chat")]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        var uid = GetCurrentUserId();
        var result = await chatService.ClearHistoryAsync(uid, ct);
        return Ok(new
        {
            isSuccess = result.IsSuccess,
            message = result.Message ?? result.ErrorMessage
        });
    }

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }
}
