using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAppSolon.Auth;
using DataCore.Models.Common;
using DataCore.Models.ViewModels;
using DataLayer.Entity;

namespace BlazorAppSolon.Services;

/// <summary>
/// سرویس کلاینت Blazor جهت دریافت و ذخیره تنظیمات عمومی سالن.
/// نکته‌ی مهم: آدرس پایه API از AuthService.ApiBase خوانده می‌شود (نه آدرس میزبان بلور)،
/// و پاسخ GET سرور «فهرست» است؛ اینجا اولین رکورد به‌عنوان تنظیمات جاری برگردانده می‌شود.
/// </summary>
public class SalonSettingApiService : BaseApiService
{
    public SalonSettingApiService(HttpClient http) : base(http)
    {
    }

    public async Task<ApiResponse<Tbl_SalonSetting>> GetSettingsAsync(CancellationToken ct = default)
    {
        try
        {
            var url = $"{AuthService.ApiBase}/api/salonsetting";
            var list = await Http.GetFromJsonAsync<List<Tbl_SalonSetting>>(url, ct);
            var first = list?.FirstOrDefault();

            return first is not null
                ? ApiResponse<Tbl_SalonSetting>.Ok(first)
                : ApiResponse<Tbl_SalonSetting>.Fail("پاسخی از سرور دریافت نشد.");
        }
        catch (Exception ex)
        {
            return ApiResponse<Tbl_SalonSetting>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> UpdateSettingsAsync(SalonSettingViewModel model, CancellationToken ct = default)
    {
        return await PutAsync<SalonSettingViewModel, bool>($"{AuthService.ApiBase}/api/salonsetting", model, ct);
    }
}
