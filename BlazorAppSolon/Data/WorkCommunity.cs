using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using BlazorAppSolon.Auth;
using DataCore.Models.ViewModels;
using DataLayer.Entity;

namespace BlazorAppSolon.Data;

/// <summary>
/// تگ‌ها و نظرات/سوالات نمونه‌کارها (پل کاتالوگ عمومی ↔ دیتابیس).
/// تگ‌ها: تگ‌های پیش‌فرض کاتالوگ + تگ‌های افزوده‌شده توسط ادمین (تطبیق با عنوان نمونه‌کار).
/// نظرات/سوالات: فقط تأییدشده‌ها با تطبیق PortfolioTitle؛ ثبت مطلب جدید از طریق API.
/// </summary>
public class WorkCommunity
{
    private readonly IDataStore _store;
    private readonly HttpClient _http;

    private Dictionary<string, string[]>? _tagsCache;
    private List<Tbl_Comment>? _commentsCache;

    public WorkCommunity(IDataStore store, HttpClient http)
    {
        _store = store;
        _http = http;
    }

    public static string Normalize(string? s) => (s ?? string.Empty).Trim();

    /// <summary>تبدیل متن تگ‌ها (جدا شده با ویرگول فارسی/انگلیسی) به آرایه</summary>
    public static string[] ParseTags(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? Array.Empty<string>()
            : raw.Split(new[] { ',', '،', ';', '؛' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>تگ‌های ادغام‌شده‌ی هر نمونه‌کار — کلید: عنوان نرمال‌شده</summary>
    public async Task<Dictionary<string, string[]>> TagsByTitleAsync()
    {
        if (_tagsCache is not null) return _tagsCache;

        var map = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in PortfolioCatalog.All())
        {
            var key = Normalize(w.Title);
            if (!map.ContainsKey(key)) map[key] = w.Tags;
        }

        try
        {
            var rows = await _store.AllAsync<Tbl_Portfoilo>();
            foreach (var r in rows.Where(r => !r.IsDelete && !string.IsNullOrWhiteSpace(r.Tags)))
            {
                var key = Normalize(r.Title);
                var merged = (map.TryGetValue(key, out var cur) ? cur : Array.Empty<string>())
                    .Concat(ParseTags(r.Tags))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                map[key] = merged;
            }
        }
        catch { /* آفلاین — تگ‌های پیش‌فرض کاتالوگ */ }

        _tagsCache = map;
        return map;
    }

    /// <summary>تگ‌های یک نمونه‌کار</summary>
    public async Task<string[]> TagsForAsync(string? workTitle)
    {
        var map = await TagsByTitleAsync();
        return map.TryGetValue(Normalize(workTitle), out var tags) ? tags : Array.Empty<string>();
    }

    /// <summary>نمونه‌کارهای دارای یک تگ مشخص</summary>
    public async Task<List<PortfolioItem>> WorksWithTagAsync(string? tag)
    {
        var map = await TagsByTitleAsync();
        var t = Normalize(tag);
        return PortfolioCatalog.All()
            .Where(w => map.TryGetValue(Normalize(w.Title), out var tags)
                && tags.Any(x => Normalize(x).Equals(t, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>نظرات و سوالات تأییدشده‌ی یک نمونه‌کار (تازه‌ترین اول)</summary>
    public async Task<List<Tbl_Comment>> CommentsForAsync(string? workTitle)
    {
        var all = await CommentsAsync();
        var key = Normalize(workTitle);
        return all
            .Where(c => c.IsApproved && !c.IsDelete && Normalize(c.PortfolioTitle) == key)
            .OrderByDescending(c => c.RegisterData)
            .ToList();
    }

    /// <summary>ثبت نظر یا سوال — پس از تأیید ادمین نمایش داده می‌شود</summary>
    public async Task<bool> SubmitAsync(CommentCreateDto dto)
    {
        try
        {
            var res = await _http.PostAsJsonAsync($"{AuthService.ApiBase}/api/comment", dto);
            if (res.IsSuccessStatusCode)
            {
                _commentsCache = null;
                return true;
            }
        }
        catch { /* آفلاین */ }
        return false;
    }

    /// <summary>تازه‌سازی کش نظرات (مثلاً پس از ثبت)</summary>
    public void Invalidate() => _commentsCache = null;

    private async Task<List<Tbl_Comment>> CommentsAsync()
    {
        if (_commentsCache is not null) return _commentsCache;
        List<Tbl_Comment> list = new();
        try { list = await _store.AllAsync<Tbl_Comment>() ?? new(); } catch { }
        _commentsCache = list;
        return list;
    }
}
