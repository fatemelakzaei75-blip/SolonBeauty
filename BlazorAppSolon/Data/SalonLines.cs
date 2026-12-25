using DataLayer.Entity;

namespace BlazorAppSolon.Data;

/// <summary>
/// منطق «لاین» سالن.
/// لاین = دسته‌بندی خدمات (Tbl_Category). وضعیت فعال/غیرفعال هر لاین همان IsActive آن است.
/// - چندلاینه: همه لاین‌های فعال در سایت دیده و قابل رزرو هستند.
/// - تک‌لاینه: فقط یک لاین فعال وجود دارد (قاعده سمت سرور هم اعمال می‌شود) و فقط همان در سایت دیده می‌شود.
/// نگاشت نام‌های پیش‌فرض به صفحات/نمونه‌کارهای موجود حفظ شده تا ظاهر سایت پیش‌فرض تغییر نکند.
/// </summary>
public sealed class LineSnapshot
{
    public bool SingleLine { get; init; }
    /// <summary>لاین‌های قابل نمایش و رزرو (در تک‌لاینه حداکثر یک مورد)</summary>
    public List<ServicePage> Lines { get; init; } = new();

    public ServicePage? Find(string? slug)
        => string.IsNullOrWhiteSpace(slug) ? null : Lines.FirstOrDefault(l => l.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public bool IsVisible(string? slug) => Find(slug) is not null;
}

public static class SalonLines
{
    /// <summary>نام دسته‌بندی‌های پیش‌فرض ↔ slug صفحات موجود</summary>
    private static readonly Dictionary<string, string> KnownSlugs = new(StringComparer.Ordinal)
    {
        ["ناخن"] = "nail",
        ["مو"] = "hair",
        ["میکاپ و عروس"] = "bride",
        ["پوست"] = "skin",
        ["مژه و ابرو"] = "lash",
    };

    public static bool IsActiveCategory(Tbl_Category c) => c.IsActive && !c.IsDelete;

    public static LineSnapshot Build(bool singleLine, IEnumerable<Tbl_Category> categories, IEnumerable<Tbl_SalonSerice> services)
    {
        var allServices = services.Where(s => !s.IsDelete).ToList();
        var active = categories
            .Where(IsActiveCategory)
            .OrderBy(c => c.RegisterData)
            .ToList();

        if (singleLine) active = active.Take(1).ToList();

        var lines = active.Select(c => ToLine(c, allServices)).ToList();
        return new LineSnapshot { SingleLine = singleLine, Lines = lines };
    }

    /// <summary>slug عمومی یک لاین: برای لاین‌های پیش‌فرض همان slug صفحات، برای لاین‌های جدید شناسه‌ی دسته‌بندی</summary>
    public static string SlugFor(Tbl_Category c)
    {
        var name = (c.CategoryName ?? string.Empty).Trim();
        return KnownSlugs.TryGetValue(name, out var slug) ? slug : c.Tc.ToString("N");
    }

    private static ServicePage ToLine(Tbl_Category c, List<Tbl_SalonSerice> services)
    {
        var name = (c.CategoryName ?? string.Empty).Trim();
        var known = KnownSlugs.TryGetValue(name, out var slug) ? PortfolioCatalog.ServiceBySlug(slug) : null;
        var slugFinal = SlugFor(c);

        var fromPrice = services
            .Where(s => s.CategoryTC == c.Tc && s.IsActive && s.Price > 0)
            .Select(s => s.Price)
            .DefaultIfEmpty(known?.FromPrice ?? 0)
            .Min();

        return new ServicePage(
            Slug: slugFinal,
            Title: name,
            Intro: known?.Intro ?? $"خدمات تخصصی {name} در سالن زیبایی حدیث با متریال مرغوب و رعایت کامل بهداشت.",
            FromPrice: fromPrice,
            HeroImage: known?.HeroImage ?? "img/hero.jpg");
    }

    /// <summary>
    /// بارگذاری لاین‌ها برای صفحات عمومی. اگر هیچ دسته‌بندی‌ای وجود نداشته باشد
    /// (مثلاً قبل از تعریف داده) به کاتالوگ پیش‌فرض برمی‌گردد تا سایت خالی نماند.
    /// </summary>
    public static async Task<LineSnapshot> LoadAsync(IDataStore store)
    {
        var settings = (await store.AllAsync<Tbl_SalonSetting>()).FirstOrDefault();
        var categories = await store.AllAsync<Tbl_Category>();
        var services = await store.AllAsync<Tbl_SalonSerice>();
        var single = settings?.IsSingleLineMode ?? false;

        if (!categories.Any())
        {
            return new LineSnapshot { SingleLine = single, Lines = PortfolioCatalog.Services.ToList() };
        }

        return Build(single, categories, services);
    }

    /// <summary>
    /// خدماتی که در لاین‌های فعال قرار دارند (برای فهرست‌های مشتری مثل رزرو و نوبت‌های من).
    /// اگر هیچ دسته‌بندی‌ای تعریف نشده باشد، همه خدمات برگردانده می‌شوند (سازگاری عقب‌رو).
    /// </summary>
    public static List<Tbl_SalonSerice> BookableServices(IEnumerable<Tbl_Category> categories, IEnumerable<Tbl_SalonSerice> services)
    {
        var cats = categories.ToList();
        var all = services.Where(s => !s.IsDelete).ToList();
        if (!cats.Any()) return all;
        var activeIds = cats.Where(IsActiveCategory).Select(c => c.Tc).ToHashSet();
        return all.Where(s => activeIds.Contains(s.CategoryTC)).ToList();
    }
}
