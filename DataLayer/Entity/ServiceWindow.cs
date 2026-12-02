using System;

namespace DataLayer.Entity
{
    /// <summary>
    /// منطق مشترک بازه‌ی غیرفعال‌سازی موقت خدمات.
    /// بازه بسته است: خدمت در «از تاریخ» تا «تا تاریخ» غیرفعال است و خارج از آن خودکار دوباره فعال می‌شود.
    /// هر دو تاریخ خالی = بدون بازه (همیشه فعال). تک‌تاریخ‌ها هم برای آینده تحمل می‌شوند.
    /// </summary>
    public static class ServiceWindow
    {
        public static bool IsInInactiveWindow(DateTime? from, DateTime? until, DateTime? now = null)
        {
            if (from is null && until is null) return false;
            var t = now ?? DateTime.Now;
            if (from is not null && t < from.Value) return false;
            if (until is not null && t > until.Value) return false;
            return true;
        }
    }
}
