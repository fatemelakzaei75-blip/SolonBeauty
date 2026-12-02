using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApiSolon.Controllers;

/// <summary>مدیریت اطلاعات پایه: Tbl_Portfoilo</summary>
[Route("api/Portfolio")]
public class PortfolioController : BaseCrudController<Tbl_Portfoilo>
{
    public PortfolioController(DatabaseContext db) : base(db) { }

    /// <summary>
    /// فهرست نمونه‌کارها — عمومی.
    /// تگ‌های ثبت‌شده‌ی ادمین باید برای بازدیدکنندگان (مشتریان) هم قابل مشاهده باشند
    /// تا صفحه‌ی هر تگ و کارت‌های نمونه‌کار درست نمایش داده شوند؛ نوشتن‌ها فقط ادمین.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public override Task<ActionResult<List<Tbl_Portfoilo>>> GetAll(CancellationToken ct = default)
        => base.GetAll(ct);
}
