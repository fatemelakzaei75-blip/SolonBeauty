using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorAppSolon.Auth;

/// <summary>
/// هندلر متمرکز HTTP برای تزریق خودکار توکن احراز هویت JWT (Bearer) به سرآیند تمام درخواست‌ها
/// بدون نیاز به کد تکراری در تک‌تک سرویس‌ها.
/// نکته: سرویس احراز هویت به‌صورت تنبل (lazy) از IServiceProvider گرفته می‌شود تا
/// وابستگی حلقوی HttpClient → Handler → JwtAuthenticationStateProvider → HttpClient پیش نیاید.
/// </summary>
public class JwtAuthorizationMessageHandler : DelegatingHandler
{
    private readonly IServiceProvider _services;

    public JwtAuthorizationMessageHandler(IServiceProvider services)
    {
        _services = services;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // resolving تنبل در لحظه ارسال درخواست — شکستن حلقه وابستگی
        var authProvider = _services.GetService(typeof(JwtAuthenticationStateProvider)) as JwtAuthenticationStateProvider;
        if (authProvider is not null)
        {
            var token = await authProvider.GetTokenAsync();

            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
