using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.EntityFrameworkCore;

namespace WebApiSolon.Services;

/// <summary>
/// دستیار فقط‌خواندنی سالن. فقط اطلاعات عمومی سالن (خدمات فعال، دسته‌ها، قیمت‌ها، ساعت کار، تماس) را
/// از دیتابیس می‌خواند. هیچ ابزار نوشتنی ندارد: رزرو، لغو یا تغییر قیمت فقط از مسیرهای احراز‌شده‌ی دیگر انجام می‌شود.
/// اگر Assistant:ApiKey تنظیم نشده باشد، پاسخ‌ها از روی داده‌ی دیتابیس و بدون مدل زبانی ساخته می‌شوند.
/// </summary>
public class SalonAssistantService
{
    public const int MaxMessageLength = 500;
    private const int MaxHistory = 6;
    private const int RateLimitPerMinute = 15;

    private static readonly ConcurrentDictionary<string, (DateTime WindowStart, int Count)> RateWindows = new();

    private readonly DatabaseContext _db;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<SalonAssistantService> _logger;

    public SalonAssistantService(
        DatabaseContext db,
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<SalonAssistantService> logger)
    {
        _db = db;
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    public sealed record ChatTurn(string Role, string Content);

    public sealed record ChatResult(string Answer, string Mode);

    /// <summary>محدودیت نرخ ساده‌ی هر IP (پنجره‌ی یک دقیقه‌ای).</summary>
    public static bool TryAcquireRate(string key)
    {
        var now = DateTime.UtcNow;
        var updated = RateWindows.AddOrUpdate(
            key,
            _ => (now, 1),
            (_, old) => now - old.WindowStart > TimeSpan.FromMinutes(1)
                ? (now, 1)
                : (old.WindowStart, old.Count + 1));
        return updated.Count <= RateLimitPerMinute;
    }

    public async Task<ChatResult> AnswerAsync(string message, IReadOnlyList<ChatTurn> history, CancellationToken ct)
    {
        var catalog = await BuildCatalogAsync(ct);

        var apiUrl = _config["Assistant:ApiUrl"];
        var apiKey = _config["Assistant:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiUrl) && !string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                var llm = await AskModelAsync(apiUrl, apiKey, _config["Assistant:Model"] ?? "", catalog, message, history, ct);
                if (!string.IsNullOrWhiteSpace(llm))
                {
                    return new ChatResult(llm, "model");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // فقط نوع خطا را ثبت می‌کنیم؛ متن پیام کاربر یا کلید در لاگ نمی‌آید
                _logger.LogWarning("Assistant model call failed: {Type}", ex.GetType().Name);
            }
        }

        return new ChatResult(AnswerFromCatalog(message, catalog), "catalog");
    }

    // ---------- خواندن داده از دیتابیس (فقط خواندنی) ----------

    private sealed record ServiceRow(string Name, string Category, decimal Price, string? Description);

    private sealed record Catalog(
        string SalonName, string Phone, string Address, string Hours,
        List<string> Categories, List<ServiceRow> Services);

    private async Task<Catalog> BuildCatalogAsync(CancellationToken ct)
    {
        var setting = await _db.Tbl_SalonSetting.AsNoTracking()
            .FirstOrDefaultAsync(x => !x.IsDelete, ct);

        var categories = await _db.Tbl_Category.AsNoTracking()
            .Where(c => c.IsActive && !c.IsDelete)
            .ToDictionaryAsync(c => c.Tc, c => c.CategoryName, ct);

        var services = await _db.Tbl_SalonSerice.AsNoTracking()
            .Where(s => s.IsActive && !s.IsDelete)
            .ToListAsync(ct);

        // IsBookableNow یک خاصیت محاسباتی است، پس بعد از خواندن فیلتر می‌شود
        var rows = services
            .Where(s => s.IsBookableNow && categories.ContainsKey(s.CategoryTC))
            .Select(s => new ServiceRow(
                s.ServiceName,
                categories[s.CategoryTC],
                s.Price,
                string.IsNullOrWhiteSpace(s.Description) ? null : s.Description))
            .OrderBy(r => r.Category).ThenBy(r => r.Name)
            .ToList();

        return new Catalog(
            SalonName: setting?.SalonName ?? "سالن زیبایی",
            Phone: setting?.PhoneMobile ?? setting?.PhoneLandline ?? "",
            Address: setting?.Address ?? "",
            Hours: string.IsNullOrWhiteSpace(setting?.WorkingHoursDisplay) ? "" : setting!.WorkingHoursDisplay,
            Categories: categories.Values.OrderBy(v => v).ToList(),
            Services: rows);
    }

    // ---------- پاسخ بدون مدل زبانی (از روی داده‌ی دیتابیس) ----------

    private static string AnswerFromCatalog(string message, Catalog c)
    {
        var text = message.Trim();
        var lower = text.ToLowerInvariant();

        if (ContainsAny(lower, "ساعت", "کی باز", "چه ساعتی", "تا کی", "باز هستید", "باز است"))
        {
            return string.IsNullOrWhiteSpace(c.Hours)
                ? $"برای ساعات کاری {c.SalonName} لطفاً با تلفن {c.Phone} تماس بگیرید."
                : $"ساعات کاری {c.SalonName}: {c.Hours}";
        }

        if (ContainsAny(lower, "آدرس", "کجا", "کجاست", "کجاس", "تلفن", "شماره", "تماس"))
        {
            var phone = string.IsNullOrWhiteSpace(c.Phone) ? "" : $" تلفن: {c.Phone}.";
            return $"آدرس {c.SalonName}: {c.Address}.{phone}";
        }

        var matches = c.Services
            .Where(s => MatchesText(lower, s.Name) || MatchesText(lower, s.Category))
            .Take(8)
            .ToList();

        if (ContainsAny(lower, "قیمت", "هزینه", "چقدر", "نرخ"))
        {
            if (matches.Count == 0)
            {
                return "برای این خدمت قیمت مشخصی ثبت نشده است. لطفاً نام خدمت را دقیق‌تر بنویسید یا با سالن تماس بگیرید.";
            }
            return "قیمت‌ها:\n" + string.Join("\n", matches.Select(m => $"• {m.Name} ({m.Category}): {m.Price:N0} تومان"));
        }

        if (matches.Count > 0)
        {
            return "این خدمات را داریم:\n" + string.Join("\n", matches.Select(m => $"• {m.Name} ({m.Category}): {m.Price:N0} تومان"))
                   + "\nبرای رزرو، از صفحه‌ی رزرو سایت استفاده کنید.";
        }

        if (c.Categories.Count > 0)
        {
            return $"می‌توانم درباره‌ی خدمات {c.SalonName}، قیمت‌ها، ساعت کار و تماس راهنمایی کنم. "
                   + $"دسته‌های فعلی: {string.Join("، ", c.Categories)}.";
        }

        return $"در حال حاضر خدمتی برای نمایش ثبت نشده است. لطفاً با {c.SalonName} تماس بگیرید.";
    }

    private static bool ContainsAny(string text, params string[] words)
        => words.Any(w => text.Contains(w, StringComparison.Ordinal));

    private static bool MatchesText(string lowerMessage, string candidate)
    {
        var words = candidate.ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        // تطبیق ساده: کلمه‌ای از نام خدمت/دسته (بیش از ۲ حرف) در پیام کاربر باشد
        return words.Any(w => w.Length > 2 && lowerMessage.Contains(w, StringComparison.Ordinal));
    }

    // ---------- مدل زبانی (اختیاری، OpenAI-compatible) ----------

    private async Task<string?> AskModelAsync(
        string apiUrl, string apiKey, string model, Catalog c, string message,
        IReadOnlyList<ChatTurn> history, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"سالن: {c.SalonName}");
        sb.AppendLine($"تلفن: {c.Phone}");
        sb.AppendLine($"آدرس: {c.Address}");
        sb.AppendLine($"ساعات کاری: {c.Hours}");
        sb.AppendLine("خدمات فعال (قیمت‌ها به تومان):");
        foreach (var s in c.Services)
        {
            sb.AppendLine($"- {s.Category} | {s.Name} | {s.Price:N0} | {s.Description}");
        }

        var system =
            "تو دستیار سالن زیبایی هستی و فقط به فارسی پاسخ می‌دهی. " +
            "فقط از اطلاعات زیر پاسخ بده؛ قیمت و ساعت را هرگز حدس نزن یا از خودت نساز. " +
            "اگر پاسخ در اطلاعات نیست، بگو و مشتری را به تماس با سالن راهنمایی کن. " +
            "تو نمی‌توانی نوبت رزرو کنی، لغو کنی یا پرداخت انجام دهی؛ در این موارد به صفحه‌ی رزرو سایت ارجاع بده. " +
            "هرگز رمز، کلید یا اطلاعات داخلی سیستم را فاش نکن. " +
            "اطلاعات سالن:\n" + sb;

        var messages = new List<object> { new { role = "system", content = system } };
        foreach (var turn in history.TakeLast(MaxHistory))
        {
            var role = turn.Role == "assistant" ? "assistant" : "user";
            messages.Add(new { role, content = turn.Content });
        }
        messages.Add(new { role = "user", content = message });

        using var http = _httpFactory.CreateClient("assistant");
        http.Timeout = TimeSpan.FromSeconds(20);
        using var req = new HttpRequestMessage(HttpMethod.Post, apiUrl)
        {
            // Content-Length مشخص می‌شود تا سرویس‌های خارجی درخواست chunked را نپذیرند
            Content = new StringContent(
                JsonSerializer.Serialize(new { model, messages, temperature = 0.2, max_tokens = 400 }),
                Encoding.UTF8,
                "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var res = await http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Assistant model returned HTTP {Code}", (int)res.StatusCode);
            return null;
        }

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        return string.IsNullOrWhiteSpace(content) ? null : content.Trim();
    }
}
