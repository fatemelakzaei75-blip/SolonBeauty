using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApiSolon.Controllers;

/// <summary>مدیریت اطلاعات پایه: Tbl_Category</summary>
[Route("api/Category")]
public class CategoryController : BaseCrudController<Tbl_Category>
{
    public CategoryController(DatabaseContext db) : base(db) { }

    /// <summary>
    /// فهرست لاین‌ها (دسته‌بندی‌ها) برای نمایش عمومی سایت — فقط خواندن.
    /// نوشتن/ویرایش همچنان فقط برای مدیر است (Authorize سطح کنترلر).
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public override async Task<ActionResult<List<Tbl_Category>>> GetAll(CancellationToken ct = default)
        => await base.GetAll(ct);

    /// <summary>
    /// در حالت تک‌لاینه حداکثر یک لاین (دسته‌بندی) می‌تواند فعال باشد.
    /// در حالت چندلاینه محدودیتی نیست.
    /// </summary>
    protected override async Task<string?> ValidateEntityAsync(Tbl_Category entity, Guid? existingTc, CancellationToken ct)
    {
        if (!entity.IsActive || entity.IsDelete) return null;

        var singleLine = await Db.Tbl_SalonSetting.AsNoTracking()
            .Where(s => !s.IsDelete)
            .Select(s => s.IsSingleLineMode)
            .FirstOrDefaultAsync(ct);
        if (!singleLine) return null;

        var otherActive = await Set.AnyAsync(c => c.IsActive && !c.IsDelete
                                                  && (existingTc == null || c.Tc != existingTc.Value), ct);
        return otherActive
            ? "سالن در حالت تک‌لاینه است و فقط یک لاین می‌تواند فعال باشد. ابتدا لاین فعلی را غیرفعال کنید یا از داشبورد ادمین لاین دیگری را انتخاب کنید."
            : null;
    }
}
