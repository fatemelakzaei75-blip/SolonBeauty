using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApiSolon.Controllers;

/// <summary>مدیریت اطلاعات پایه: Tbl_SalonSerice</summary>
[Route("api/SalonService")]
public class SalonServiceController : BaseCrudController<Tbl_SalonSerice>
{
    public SalonServiceController(DatabaseContext db) : base(db) { }

    /// <summary>
    /// فهرست خدمات سالن برای نمایش عمومی (کاتالوگ + وضعیت قابل رزرو بودن/بازه‌ی غیرفعال‌سازی).
    /// نوشتن/ویرایش همچنان فقط برای مدیر (Authorize سطح کنترلر).
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public override async Task<ActionResult<List<Tbl_SalonSerice>>> GetAll(CancellationToken ct = default)
        => await base.GetAll(ct);
}
