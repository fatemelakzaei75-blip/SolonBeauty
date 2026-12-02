using System;
using System.Collections.Generic;
using System.Linq;
using DataLayer.Entity;

namespace BlazorAppSolon.Data;

/// <summary>
/// بررسی وضعیت «قابل رزرو بودن» خدمات از روی آیتم‌های «فهرست خدمات سالن» (بازه‌ی غیرفعال‌سازی موقت).
/// تطبیق با نام خدمت (حذف فاصله‌ی اضافی/تفاوت حروف کوچک و بزرگ) — همان قاعده‌ای که سمت سرور اعمال می‌شود.
/// </summary>
public static class ServiceBookability
{
    public static string Normalize(string? name) => (name ?? string.Empty).Trim();

    /// <summary>نام خدماتی که هم‌اکنون غیرفعال‌اند (در بازه‌ی غیرفعال موقت یا با وضعیت غیرفعال)</summary>
    public static HashSet<string> InactiveNames(IEnumerable<Tbl_SalonSerice> items, DateTime? now = null)
    {
        return items
            .Where(s => !s.IsDelete && !s.IsBookableNow)
            .Select(s => Normalize(s.ServiceName))
            .Where(n => n.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>آیا خدمتی با این نام هم‌اکنون غیرفعال است؟</summary>
    public static bool IsInactive(HashSet<string> inactiveNames, string? serviceName)
        => serviceName is not null && inactiveNames.Contains(Normalize(serviceName));
}
