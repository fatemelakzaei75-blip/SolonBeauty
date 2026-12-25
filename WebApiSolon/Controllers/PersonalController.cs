using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApiSolon.Controllers;

/// <summary>مدیریت اطلاعات پایه: Tbl_Personal</summary>
[Route("api/Personal")]
public class PersonalController : BaseCrudController<Tbl_Personal>
{
    public PersonalController(DatabaseContext db) : base(db) { }

    /// <summary>
    /// فهرست پرسنل — برای بازدیدکنندگان فقط با فیلدهای قابل نمایش در سایت
    /// (کاربرگ متخصصین و انتخاب متخصص در رزرو آنلاین).
    /// شماره موبایل، کد پرسنلی و تاریخ تولد پرسنل هرگز به بازدیدکننده‌ی ناشناس
    /// برنمی‌گردد؛ نسخه‌ی کامل رکوردها فقط برای ادمین (مسیرهای دیگر این کنترلر).
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public override async Task<ActionResult<List<Tbl_Personal>>> GetAll(CancellationToken ct = default)
    {
        // ادمین نسخه‌ی کامل را می‌بیند تا جدول پرسنل پنل مدیریت درست ویرایش شود
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
            return await base.GetAll(ct);

        var publicFields = await Query
            .Where(p => p.IsApproved)
            .Select(p => new Tbl_Personal
            {
                Tc = p.Tc,
                salon_Tc = p.salon_Tc,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Avatar = p.Avatar,
                Specialty = p.Specialty,
                Line = p.Line,
                ExperienceYears = p.ExperienceYears,
                Bio = p.Bio,
                WorkingDays = p.WorkingDays,
                WorkingHours = p.WorkingHours,
                IsApproved = p.IsApproved,
                TC_Service = p.TC_Service,
                // فیلدهای حساس عمداً خالی برمی‌گردند
                Mobile = string.Empty,
                PersonalCode = string.Empty,
                BirthDate = default
            })
            .ToListAsync(ct);

        return Ok(publicFields);
    }
}
