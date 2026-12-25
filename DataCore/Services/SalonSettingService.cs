using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DataCore.Interfaces;
using DataCore.Models.ViewModels;
using DataLayer.Context;
using DataLayer.Entity;
using Microsoft.EntityFrameworkCore;

namespace DataCore.Services;

/// <summary>
/// پیاده‌سازی سرویس تنظیمات عمومی و پیکربندی‌های سالن زیبایی
/// </summary>
public class SalonSettingService : BaseRepository<Tbl_SalonSetting>, ISalonSettingService
{
    public SalonSettingService(DatabaseContext db) : base(db)
    {
    }

    public async Task<Tbl_SalonSetting> GetSettingsAsync(CancellationToken ct = default)
    {
        var settings = await QueryNoTracking.FirstOrDefaultAsync(ct);
        if (settings is not null)
        {
            return settings;
        }

        var defaultSettings = new Tbl_SalonSetting
        {
            Tc = Guid.NewGuid(),
            SalonName = "سالن زیبایی حدیث",
            SalonLatinName = "Hadis Beauty",
            HeroSubtitle = "تجربه‌ای آرام، لوکس و حرفه‌ای از خدمات زیبایی",
            IntroText = "ارائه‌دهنده تخصصی‌ترین خدمات زیبایی، مراقبت و سلامت پوست و مو",
            AboutText = "ما در سالن زیبایی حدیث باور داریم که زیبایی طبیعی هر فرد شایسته درخشش است.",
            Theme = "luxury",
            PhoneLandline = "021-12345678",
            PhoneMobile = "09120000001",
            Email = "info@hadisbeauty.salon",
            Address = "تهران، زعفرانیه، خیابان مقدس اردبیلی، پلاک ۲۴",
            WorkingHoursDisplay = "شنبه تا پنج‌شنبه: ۹:۰۰ الی ۲۱:۰۰",
            InstagramUrl = "https://instagram.com/hadisbeauty.salon",
            TelegramUrl = "https://t.me/hadisbeauty",
            WhatsAppUrl = "https://wa.me/989120000001",
            DomesticSocialUrl = "https://eitaa.com/hadisbeauty",
            OpeningHour = new TimeSpan(9, 0, 0),
            ClosingHour = new TimeSpan(21, 0, 0),
            IsActive = true,
            RegisterData = DateTime.Now,
            IsDelete = false
        };

        await InsertAsync(defaultSettings, ct);
        return defaultSettings;
    }

    public async Task<List<Tbl_SalonSetting>> GetAllSettingsAsync(CancellationToken ct = default)
    {
        // اگر رکوردی وجود ندارد، رکورد پیش‌فرض ساخته می‌شود تا کلاینت همیشه حداقل یک مورد ببیند
        var settings = await QueryNoTracking.ToListAsync(ct);
        if (settings.Count == 0)
        {
            settings.Add(await GetSettingsAsync(ct));
        }
        return settings;
    }

    public async Task<bool> UpdateSettingsAsync(SalonSettingViewModel model, CancellationToken ct = default)
    {
        var settings = await Set.FirstOrDefaultAsync(s => !s.IsDelete, ct);
        if (settings is null)
        {
            settings = new Tbl_SalonSetting
            {
                Tc = Guid.NewGuid(),
                IsActive = true,
                RegisterData = DateTime.Now
            };
            Set.Add(settings);
        }

        settings.SalonName = model.SalonName;
        settings.SalonLatinName = model.EnglishName;
        settings.HeroSubtitle = model.Slogan;
        settings.AboutText = model.AboutText;
        settings.WorkingHoursDisplay = $"{model.WorkingDays} - {model.WorkingHours}";
        settings.PhoneLandline = model.PhonePrimary;
        settings.PhoneMobile = model.PhoneSecondary;
        settings.Address = model.Address;
        settings.InstagramUrl = model.InstagramUrl;
        settings.TelegramUrl = model.TelegramUrl;
        settings.WhatsAppUrl = model.WhatsAppNumber;
        settings.Theme = model.ActiveTheme;

        return await Db.SaveChangesAsync(ct) > 0;
    }

    /// <summary>
    /// به‌روزرسانی کامل تنظیمات سالن بر اساس خود موجودیت (مسیر پنل ادمین / EntityCrud).
    /// تمام فیلدهای قابل‌ویرایش از جمله «حالت تک‌لاینه»، «اسلاگ لاین فعال» و «نام لاتین» ذخیره می‌شوند.
    /// فیلدهای سیستمی (ID، Tc، تاریخ ثبت و وضعیت حذف) دست‌نخورده می‌مانند.
    /// </summary>
    public async Task<string?> SingleLineViolationAsync(bool singleLine, CancellationToken ct = default)
    {
        if (!singleLine) return null;
        var activeCount = await Db.Tbl_Category.CountAsync(c => c.IsActive && !c.IsDelete, ct);
        return activeCount > 1
            ? $"حالت تک‌لاینه فقط با یک لاین فعال سازگار است؛ اکنون {activeCount} لاین فعال دارید. از داشبورد ادمین «تک‌لاینه» را انتخاب کنید تا یک لاین را انتخاب کنید."
            : null;
    }

    public async Task<bool> UpdateEntityAsync(Guid tc, Tbl_SalonSetting model, CancellationToken ct = default)
    {
        var settings = await Set.FirstOrDefaultAsync(s => s.Tc == tc && !s.IsDelete, ct)
                       ?? await Set.FirstOrDefaultAsync(s => !s.IsDelete, ct);

        if (settings is null)
        {
            // رکوردی وجود ندارد؛ یک رکورد جدید با همان شناسه ساخته می‌شود
            settings = new Tbl_SalonSetting
            {
                Tc = tc == Guid.Empty ? Guid.NewGuid() : tc,
                IsActive = true,
                RegisterData = DateTime.Now
            };
            Set.Add(settings);
        }

        // ---------- هویت و برندینگ ----------
        settings.SalonName = model.SalonName;
        settings.SalonLatinName = model.SalonLatinName;
        settings.LogoUrl = model.LogoUrl;
        settings.HeroSubtitle = model.HeroSubtitle;
        settings.IntroText = model.IntroText;
        settings.AboutText = model.AboutText;

        // ---------- ساختار سالن: تک‌لاینه / چندلاینه ----------
        settings.IsSingleLineMode = model.IsSingleLineMode;
        settings.ActiveLineSlug = model.ActiveLineSlug;

        // ---------- ساعت فعالیت ----------
        settings.OpeningHour = model.OpeningHour;
        settings.ClosingHour = model.ClosingHour;
        settings.OffHoursMessage = model.OffHoursMessage;

        // ---------- تم ----------
        settings.Theme = model.Theme;

        // ---------- اطلاعات تماس و آدرس ----------
        settings.PhoneLandline = model.PhoneLandline;
        settings.PhoneMobile = model.PhoneMobile;
        settings.Email = model.Email;
        settings.Address = model.Address;
        settings.WorkingHoursDisplay = model.WorkingHoursDisplay;

        // ---------- شبکه‌های اجتماعی ----------
        settings.InstagramUrl = model.InstagramUrl;
        settings.TelegramUrl = model.TelegramUrl;
        settings.WhatsAppUrl = model.WhatsAppUrl;
        settings.DomesticSocialUrl = model.DomesticSocialUrl;

        // ---------- اسلایدر هیرو ----------
        settings.HeroSliderImages = model.HeroSliderImages;

        settings.IsActive = model.IsActive;

        await Db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>حذف منطقی رکورد تنظیمات (در عمل به‌ندرت استفاده می‌شود؛ تنظیمات رکوردی ماندگار است)</summary>
    public async Task<bool> DeleteSettingsAsync(Guid tc, CancellationToken ct = default)
    {
        var settings = await Set.FirstOrDefaultAsync(s => s.Tc == tc && !s.IsDelete, ct);
        if (settings is null)
        {
            return false;
        }

        settings.IsDelete = true;
        settings.IsActive = false;
        return await Db.SaveChangesAsync(ct) > 0;
    }
}
