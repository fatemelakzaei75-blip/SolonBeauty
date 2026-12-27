using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BlazorAppSolon.Auth;

/// <summary>
/// سرویس ورود: ابتدا تلاش می کند از WebApi (JWT واقعی) توکن بگیرد؛
/// اگر API در دسترس نبود، در حالت نمونه یک توکن JWT محلی برای دموی پنل ها می سازد.
/// </summary>
public class AuthService
{
    private readonly HttpClient _http;
    private readonly JwtAuthenticationStateProvider _authState;

    /// <summary>آدرس WebApi — در صورت انتشار جداگانه اینجا تنظیم شود</summary>
    public static string ApiBase { get; set; } = "";

    public AuthService(HttpClient http, JwtAuthenticationStateProvider authState)
    {
        _http = http; _authState = authState;
    }

    public async Task<(bool Ok, string Message)> SendCodeAsync(string mobile)
    {
        mobile = DigitHelper.Normalize(mobile);
        try
        {
            var res = await _http.PostAsJsonAsync($"{ApiBase}/api/auth/send-code", new SendCodeRequest { MobileNumber = mobile });
            if (res.IsSuccessStatusCode)
                return (true, "کد تأیید ارسال شد.");
        }
        catch { /* API در دسترس نیست — حالت نمونه */ }

        return (false, "ارتباط با سرور برقرار نشد. لطفاً بعداً دوباره تلاش کنید.");
    }

    public async Task<(bool Ok, string Message, LoginResponse? User)> LoginAsync(LoginRequest request)
    {
        // ارقام فارسی/عربی و فاصله های اضافی پاک می شوند
        request.MobileNumber = DigitHelper.Normalize(request.MobileNumber);
        request.Code = DigitHelper.Normalize(request.Code);

        // ۱) تلاش برای ورود از طریق WebApi
        try
        {
            var res = await _http.PostAsJsonAsync($"{ApiBase}/api/auth/login", request);
            if (res.IsSuccessStatusCode)
            {
                var user = await res.Content.ReadFromJsonAsync<LoginResponse>();
                if (user is not null && !string.IsNullOrEmpty(user.Token))
                {
                    await _authState.MarkUserAsAuthenticatedAsync(user.Token);
                    return (true, "ورود موفق", user);
                }
            }
        }
        catch { /* API در دسترس نیست — حالت نمونه */ }

        return (false, "ورود انجام نشد. ارتباط با سرور برقرار نیست.", null);
    }

    /// <summary>روش دوم ورود: شماره موبایل + رمز عبور (بند ۱۳ سند)</summary>
    public async Task<(bool Ok, string Message, LoginResponse? User)> LoginWithPasswordAsync(string mobile, string password)
    {
        mobile = DigitHelper.Normalize(mobile);
        try
        {
            var res = await _http.PostAsJsonAsync($"{ApiBase}/api/auth/login-password", new LoginPasswordRequest
            {
                MobileNumber = mobile,
                Password = password
            });
            if (res.IsSuccessStatusCode)
            {
                var user = await res.Content.ReadFromJsonAsync<LoginResponse>();
                if (user is not null && !string.IsNullOrEmpty(user.Token))
                {
                    await _authState.MarkUserAsAuthenticatedAsync(user.Token);
                    return (true, "ورود با رمز عبور موفقیت‌آمیز بود", user);
                }
            }
        }
        catch { }

        return (false, "ورود با رمز عبور غیرفعال است. لطفاً با کد پیامکی وارد شوید.", null);
    }

    /// <summary>بازیابی رمز عبور با OTP پیامکی (بند ۱۳ سند)</summary>
    public async Task<(bool Ok, string Message)> ResetPasswordAsync(string mobile, string code, string newPassword)
    {
        mobile = DigitHelper.Normalize(mobile);
        code = DigitHelper.Normalize(code);
        try
        {
            var res = await _http.PostAsJsonAsync($"{ApiBase}/api/auth/reset-password", new ResetPasswordRequest
            {
                MobileNumber = mobile,
                Code = code,
                NewPassword = newPassword
            });
            if (res.IsSuccessStatusCode) return (true, "رمز عبور با موفقیت به‌روز شد.");
        }
        catch { }

        return (false, "کد تأیید نادرست است.");
    }

    public Task LogoutAsync() => _authState.MarkUserAsLoggedOutAsync();

}
