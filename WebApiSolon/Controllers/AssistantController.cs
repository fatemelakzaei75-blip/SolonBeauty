using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApiSolon.Services;

namespace WebApiSolon.Controllers;

/// <summary>دستیار فقط‌خواندنی سایت (مرحله‌ی ۱). بدون نیاز به ورود، با محدودیت نرخ.</summary>
[ApiController]
[Route("api/assistant")]
public class AssistantController : ControllerBase
{
    private readonly SalonAssistantService _assistant;

    public AssistantController(SalonAssistantService assistant)
    {
        _assistant = assistant;
    }

    public sealed class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatTurnDto>? History { get; set; }
    }

    public sealed class ChatTurnDto
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
    }

    public sealed class ChatResponse
    {
        public string Answer { get; set; } = string.Empty;
        public string Mode { get; set; } = string.Empty;
    }

    [AllowAnonymous]
    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request, CancellationToken ct)
    {
        var message = (request.Message ?? string.Empty).Trim();
        if (message.Length == 0)
        {
            return BadRequest(new { Success = false, Message = "پیام خالی است." });
        }
        if (message.Length > SalonAssistantService.MaxMessageLength)
        {
            return BadRequest(new
            {
                Success = false,
                Message = $"پیام نباید بیشتر از {SalonAssistantService.MaxMessageLength} کاراکتر باشد."
            });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "-";
        if (!SalonAssistantService.TryAcquireRate(ip))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                Success = false,
                Message = "تعداد پیام‌ها زیاد است. کمی بعد دوباره تلاش کنید."
            });
        }

        var history = (request.History ?? new List<ChatTurnDto>())
            .Where(h => !string.IsNullOrWhiteSpace(h.Content) && h.Content.Length <= SalonAssistantService.MaxMessageLength)
            .Select(h => new SalonAssistantService.ChatTurn(h.Role, h.Content.Trim()))
            .ToList();

        var result = await _assistant.AnswerAsync(message, history, ct);
        return Ok(new ChatResponse { Answer = result.Answer, Mode = result.Mode });
    }
}
