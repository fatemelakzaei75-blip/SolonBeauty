using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataCore.Interfaces;
using DataCore.Models.Common;
using DataCore.Models.ViewModels;
using DataLayer.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApiSolon.Controllers;

/// <summary>
/// کنترلر RESTful مدیریت تنظیمات عمومی سالن (بندهای ۱، ۲، ۴، ۶، ۲۲ و ۲۳ سند)
/// مسیرها با قرارداد کلاینت (ApiDataStore / EntityCrud) یکپارچه شده‌اند:
///   GET    /api/SalonSetting          → فهرست تنظیمات (عمومی — برای سایت و پنل)
///   PUT    /api/SalonSetting/{tc}     → ویرایش کامل تنظیمات شامل تک‌لاینه و نام لاتین (ادمین)
///   POST   /api/SalonSetting          → ایجاد/به‌روزرسانی تنظیمات (ادمین)
///   DELETE /api/SalonSetting/{tc}     → حذف منطقی (ادمین)
///   PUT    /api/SalonSetting          → مسیر قدیمی با ViewModel (سازگاری عقب‌رو)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SalonSettingController : BaseApiController
{
    private readonly ISalonSettingService _settingService;

    public SalonSettingController(ISalonSettingService settingService)
    {
        _settingService = settingService;
    }

    /// <summary>
    /// فهرست تنظیمات سالن (عمومی) — سازگار با ApiDataStore کلاینت که List انتظار دارد.
    /// اگر رکوردی وجود نداشته باشد، رکورد پیش‌فرض به‌صورت خودکار ساخته می‌شود.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<Tbl_SalonSetting>>> GetAll(CancellationToken ct = default)
    {
        Response.Headers.Append("Link", "</api/salonsetting>; rel=\"self\"");
        var list = await _settingService.GetAllSettingsAsync(ct);
        return Ok(list);
    }

    /// <summary>
    /// دریافت تنظیمات عمومی سالن (عمومی) — پاسخ تکی برای مصرف‌کننده‌های قدیمی‌تر
    /// </summary>
    [AllowAnonymous]
    [HttpGet("single")]
    public async Task<ActionResult<Tbl_SalonSetting>> GetSettings(CancellationToken ct = default)
    {
        Response.Headers.Append("Link", "</api/salonsetting/single>; rel=\"self\"");
        var settings = await _settingService.GetSettingsAsync(ct);
        return Ok(settings);
    }

    /// <summary>
    /// ذخیره و به‌روزرسانی کامل تنظیمات سالن بر اساس موجودیت (مخصوص ادمین).
    /// این مسیر همان مقصد ویرایش پنل ادمین است و همه فیلدها از جمله
    /// «حالت تک‌لاینه»، «اسلاگ لاین فعال» و «نام لاتین سالن» را ذخیره می‌کند.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("{tc:guid}")]
    public async Task<ActionResult> UpdateEntity(
        Guid tc,
        [FromBody] Tbl_SalonSetting model,
        CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var lineError = await _settingService.SingleLineViolationAsync(model.IsSingleLineMode, ct);
        if (lineError is not null)
        {
            return BadRequest(new { Success = false, Message = lineError });
        }

        var ok = await _settingService.UpdateEntityAsync(tc, model, ct);
        if (!ok)
        {
            return BadRequest(new { Success = false, Message = "به‌روزرسانی تنظیمات با شکست مواجه شد" });
        }

        return Ok(new { Success = true, Message = "تنظیمات سالن با موفقیت ذخیره شد" });
    }

    /// <summary>
    /// ایجاد یا به‌روزرسانی تنظیمات سالن (مخصوص ادمین) — از آنجا که تنظیمات سالن
    /// ماهیتاً تک‌رکوردی است، این مسیر در عمل همان رکورد واحد را ایجاد/به‌روزرسانی می‌کند.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult> CreateOrUpdate(
        [FromBody] Tbl_SalonSetting model,
        CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var lineError = await _settingService.SingleLineViolationAsync(model.IsSingleLineMode, ct);
        if (lineError is not null)
        {
            return BadRequest(new { Success = false, Message = lineError });
        }

        var ok = await _settingService.UpdateEntityAsync(model.Tc, model, ct);
        if (!ok)
        {
            return BadRequest(new { Success = false, Message = "ذخیره تنظیمات با شکست مواجه شد" });
        }

        return Ok(new { Success = true, Message = "تنظیمات سالن با موفقیت ذخیره شد" });
    }

    /// <summary>
    /// حذف منطقی رکورد تنظیمات (مخصوص ادمین)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{tc:guid}")]
    public async Task<ActionResult> Delete(Guid tc, CancellationToken ct = default)
    {
        var ok = await _settingService.DeleteSettingsAsync(tc, ct);
        if (!ok)
        {
            return NotFound(new { Success = false, Message = "رکورد یافت نشد" });
        }

        return Ok(new { Success = true, Message = "رکورد با موفقیت حذف گردید" });
    }

    /// <summary>
    /// ذخیره و به‌روزرسانی تنظیمات سالن با ViewModel (مسیر قدیمی — سازگاری عقب‌رو)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<ActionResult> UpdateSettings(
        [FromBody] SalonSettingViewModel model,
        CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var ok = await _settingService.UpdateSettingsAsync(model, ct);
        if (!ok)
        {
            return BadRequest(new { Success = false, Message = "به‌روزرسانی تنظیمات با شکست مواجه شد" });
        }

        return Ok(new { Success = true, Message = "تنظیمات سالن با موفقیت ذخیره شد" });
    }
}
