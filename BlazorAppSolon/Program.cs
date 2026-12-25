using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using BlazorAppSolon;
using BlazorAppSolon.Auth;
using BlazorAppSolon.Data;
using BlazorAppSolon.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// ثبت پایه HttpClient برای درخواست‌های کلاینت — مجهز به هندلر تزریق خودکار توکن JWT
// (پیش‌تر هندلر ساخته می‌شد ولی به HttpClient وصل نمی‌شد؛ نتیجه خطای 401 در درخواست‌های ادمین بود)
builder.Services.AddScoped<JwtAuthorizationMessageHandler>();
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<JwtAuthorizationMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler)
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
    };
});

// ---------- احراز هویت متمرکز JWT ----------
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
builder.Services.AddScoped<AuthService>();
builder.Services.AddAuthorizationCore();

// ---------- سرویس‌های ارتباطی استاندارد با WebApi (بر اساس بند ۱۴ و ۱۵) ----------
builder.Services.AddScoped<ReservationApiService>();
builder.Services.AddScoped<NotificationApiService>();
builder.Services.AddScoped<ReportApiService>();
builder.Services.AddScoped<DiscountApiService>();
builder.Services.AddScoped<SalonSettingApiService>();

// مراحل واقعی بارگذاری برای صفحه آغاز (فاز دوم نوار پیشرفت)
builder.Services.AddScoped<BootService>();
builder.Services.AddScoped<BlazorAppSolon.Data.WorkCommunity>();

// ---------- منبع داده و کش پنل‌ها ----------
builder.Services.AddSingleton<MockDb>();
builder.Services.AddScoped<IDataStore, ApiDataStore>();
builder.Services.AddScoped<FavoriteService>();
builder.Services.AddScoped<UploadService>();
builder.Services.AddScoped<ReservationClient>();
builder.Services.AddScoped<DataCore.Interfaces.ISeoService, DataCore.Services.SeoService>();

// خواندن آدرس پایه API از تنظیمات محیطی wwwroot/appsettings.json
using (var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) })
{
    try
    {
        var cfg = await http.GetFromJsonAsync<Dictionary<string, string>>("appsettings.json");
        if (cfg is not null && cfg.TryGetValue("ApiBaseUrl", out var apiBase))
        {
            AuthService.ApiBase = apiBase.TrimEnd('/');
        }
    }
    catch
    {
        // استفاده از مقادیر پیش‌فرض در صورت نبود فایل تنظیمات
    }
}

await builder.Build().RunAsync();
