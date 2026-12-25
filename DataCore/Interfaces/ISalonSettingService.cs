using System;
using System.Threading;
using System.Threading.Tasks;
using DataCore.Models.ViewModels;
using DataLayer.Entity;

namespace DataCore.Interfaces;

public interface ISalonSettingService
{
    Task<Tbl_SalonSetting> GetSettingsAsync(CancellationToken ct = default);

    Task<List<Tbl_SalonSetting>> GetAllSettingsAsync(CancellationToken ct = default);

    Task<bool> UpdateSettingsAsync(SalonSettingViewModel model, CancellationToken ct = default);

    Task<bool> UpdateEntityAsync(Guid tc, Tbl_SalonSetting model, CancellationToken ct = default);

    /// <summary>
    /// در حالت تک‌لاینه بیش از یک لاین (دسته‌بندی) فعال نمی‌تواند وجود داشته باشد.
    /// خروجی: پیام خطا، یا null اگر ذخیره مجاز است.
    /// </summary>
    Task<string?> SingleLineViolationAsync(bool singleLine, CancellationToken ct = default);

    Task<bool> DeleteSettingsAsync(Guid tc, CancellationToken ct = default);
}
