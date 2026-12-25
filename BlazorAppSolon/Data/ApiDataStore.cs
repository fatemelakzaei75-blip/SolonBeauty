using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlazorAppSolon.Auth;
using DataLayer.Entity;
using DataLayer.Entity.BaseEntity;
using Microsoft.JSInterop;

namespace BlazorAppSolon.Data;

/// <summary>
/// پیاده سازی دسترسی به داده از طریق WebApi (کنترلرهای CRUD با احراز هویت JWT).
/// اگر سرویس در دسترس نباشد، به صورت خودکار به داده نمونه محلی (MockDb) برمی گردد
/// تا پنل ها همیشه قابل استفاده بمانند.
///
/// نکات اصلاح‌شده:
/// ۱) گزینه‌های JSON مجهز به مبدل رشته‌ای Enum هستند؛ سرور Enumها را رشته می‌فرستاد و
///    کلاینت بدون این مبدل در deserialize خطا می‌گرفت و بی‌صدا به داده نمونه برمی‌گشت.
/// ۲) پاسخ ناموفق سرور (مثل 404 یا 401) دیگر «ذخیره موفق» گزارش نمی‌شود؛ پرچم IsOnline
///    صادقانه false می‌شود تا رابط کاربری به کاربر هشدار دهد.
/// ۳) ویرایش آفلاین «تنظیمات سالن» در localStorage مرورگر ماندگار می‌شود تا با رفرش
///    صفحه از بین نرود و سایت در همان مرورگر تغییر را نشان دهد.
/// </summary>
public class ApiDataStore : IDataStore
{
    private readonly HttpClient _http;
    private readonly MockDb _mock;
    private readonly JwtAuthenticationStateProvider _auth;
    private readonly IJSRuntime _js;

    private bool _online = true;
    public bool IsOnline => _online;

    /// <summary>آخرین خطای ارتباط با سرور (برای نمایش صادقانه به کاربر)؛ null یعنی بدون خطا.</summary>
    public string? LastError { get; private set; }

    private const string SettingsStorageKey = "solon.settings.offline";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiDataStore(HttpClient http, MockDb mock, JwtAuthenticationStateProvider auth, IJSRuntime js)
    {
        _http = http; _mock = mock; _auth = auth; _js = js;
    }

    /// <summary>مسیر API هر موجودیت (بر اساس EntityRegistry)</summary>
    private static string Route<T>() => EntityRegistry.ApiRouteFor(typeof(T));

    private async Task EnsureTokenAsync()
    {
        if (_http.DefaultRequestHeaders.Authorization is not null) return;
        var token = await _auth.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
            _http.DefaultRequestHeaders.Authorization = new("Bearer", token);
    }

    /// <summary>
    /// پاسخ 400/409 یعنی سرور در دسترس است و قاعده‌ی کسب‌وکار را رد کرده (مثلاً تک‌لاینه با دو لاین فعال).
    /// این حالت «آفلاین» نیست؛ تغییر نباید در حافظه‌ی محلی هم ذخیره شود. پیام فارسی سرور در LastError قرار می‌گیرد.
    /// </summary>
    private async Task<bool> RefuseByServerAsync(HttpResponseMessage res)
    {
        if (res.StatusCode != HttpStatusCode.BadRequest && res.StatusCode != HttpStatusCode.Conflict)
            return false;

        _online = true;
        string? message = null;
        try
        {
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    if (prop.Name.Equals("message", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                    {
                        message = prop.Value.GetString();
                        break;
                    }
                }
            }
        }
        catch { /* پاسخ غیر JSON */ }

        LastError = message ?? "سرور تغییر را نپذیرفت";
        return true;
    }

    /// <summary>ثبت نتیجه‌ی پاسخ سرور روی پرچم آنلاین و پیام خطا</summary>
    private void NoteResponse(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode)
        {
            _online = true;
            LastError = null;
            return;
        }

        _online = false;
        LastError = res.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                "دسترسی ادمین لازم است — دوباره وارد شوید",
            HttpStatusCode.NotFound =>
                "مسیر API روی سرور پیدا نشد (نسخه سرور را به‌روزرسانی کنید)",
            _ => $"خطای سرور (کد {(int)res.StatusCode})"
        };
    }

    private void NoteException(Exception ex)
    {
        _online = false;
        LastError = $"ارتباط با سرور برقرار نشد ({ex.GetType().Name})";
    }

    // ---------------------- ماندگاری آفلاین تنظیمات سالن ----------------------

    /// <summary>اگر تنظیمات سالن به‌صورت آفلاین ویرایش شده باشد، روی داده نمونه سایه می‌اندازد</summary>
    private async Task<Tbl_SalonSetting?> LoadOfflineSettingsAsync()
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", SettingsStorageKey);
            return string.IsNullOrWhiteSpace(json)
                ? null
                : JsonSerializer.Deserialize<Tbl_SalonSetting>(json, JsonOptions);
        }
        catch { return null; }
    }

    private async Task SaveOfflineSettingsAsync(Tbl_SalonSetting settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            await _js.InvokeVoidAsync("localStorage.setItem", SettingsStorageKey, json);
        }
        catch { }
    }

    /// <summary>اعمال تنظیمات ذخیره‌شده‌ی آفلاین روی MockDb تا کل سایت مقادیر جدید را ببیند</summary>
    private async Task<List<T>> MockSettingsWithOfflineAsync<T>() where T : Tbl_BaseEntity
    {
        var list = _mock.All<T>();
        if (typeof(T) == typeof(Tbl_SalonSetting))
        {
            var offline = await LoadOfflineSettingsAsync();
            if (offline is not null)
            {
                var typed = list.Cast<Tbl_SalonSetting>().ToList();
                if (typed.Count > 0)
                {
                    // همان رکورد نمونه را با مقادیر ذخیره‌شده جایگزین کن
                    offline.Tc = typed[0].Tc;
                    offline.ID = typed[0].ID;
                    offline.RegisterData = typed[0].RegisterData;
                    _mock.Update(offline);
                    list = _mock.All<T>();
                }
            }
        }
        return list;
    }

    // ---------------------- عملیات اصلی ----------------------

    public async Task<List<T>> AllAsync<T>() where T : Tbl_BaseEntity
    {
        try
        {
            await EnsureTokenAsync();
            var url = $"{AuthService.ApiBase}/api/{Route<T>()}";
            var data = await _http.GetFromJsonAsync<List<T>>(url, JsonOptions);
            if (data is not null) { _online = true; LastError = null; return data; }
        }
        catch (Exception ex) { NoteException(ex); }

        return await MockSettingsWithOfflineAsync<T>();
    }

    public async Task<T?> FindAsync<T>(Guid tc) where T : Tbl_BaseEntity
    {
        try
        {
            await EnsureTokenAsync();
            var item = await _http.GetFromJsonAsync<T>($"{AuthService.ApiBase}/api/{Route<T>()}/{tc}", JsonOptions);
            if (item is not null) { _online = true; LastError = null; return item; }
        }
        catch (Exception ex) { NoteException(ex); }

        return _mock.Find<T>(tc);
    }

    public async Task<bool> AddAsync<T>(T entity) where T : Tbl_BaseEntity
    {
        try
        {
            await EnsureTokenAsync();
            var res = await _http.PostAsJsonAsync($"{AuthService.ApiBase}/api/{Route<T>()}", entity, JsonOptions);
            NoteResponse(res);
            if (res.IsSuccessStatusCode) return true;
        }
        catch (Exception ex) { NoteException(ex); }

        _mock.Add(entity);
        if (entity is Tbl_SalonSetting s) await SaveOfflineSettingsAsync(s);
        return true;
    }

    public async Task<bool> UpdateAsync<T>(T entity) where T : Tbl_BaseEntity
    {
        try
        {
            await EnsureTokenAsync();
            var res = await _http.PutAsJsonAsync($"{AuthService.ApiBase}/api/{Route<T>()}/{entity.Tc}", entity, JsonOptions);
            NoteResponse(res);
            if (res.IsSuccessStatusCode) return true;
            if (await RefuseByServerAsync(res)) return false;
        }
        catch (Exception ex) { NoteException(ex); }

        _mock.Update(entity);
        // ماندگاری ویرایش آفلاین تنظیمات سالن در مرورگر تا با رفرش از بین نرود
        if (entity is Tbl_SalonSetting s) await SaveOfflineSettingsAsync(s);
        return true;
    }

    public async Task<bool> DeleteAsync<T>(Guid tc) where T : Tbl_BaseEntity
    {
        try
        {
            await EnsureTokenAsync();
            var res = await _http.DeleteAsync($"{AuthService.ApiBase}/api/{Route<T>()}/{tc}");
            NoteResponse(res);
            if (res.IsSuccessStatusCode) return true;
        }
        catch (Exception ex) { NoteException(ex); }

        _mock.Delete<T>(tc);
        return true;
    }

    public async Task<int> CountAsync<T>() where T : Tbl_BaseEntity => (await AllAsync<T>()).Count;
}
