using System;
using System.ComponentModel.DataAnnotations;

namespace DataCore.Models.ViewModels;

public class CommentViewModel
{
    public Guid Tc { get; set; }

    public string AuthorName { get; set; } = string.Empty;

    public string? AuthorMobile { get; set; }

    public string Content { get; set; } = string.Empty;

    public int Rating { get; set; } = 5;

    public Guid? PersonalTC { get; set; }

    public Guid? ServiceTC { get; set; }

    public bool IsApproved { get; set; }

    public DateTime RegisterData { get; set; }

    /// <summary>عنوان نمونه‌کار مرتبط (خالی = نظر عمومی)</summary>
    public string? PortfolioTitle { get; set; }

    /// <summary>آیا «سوال» است؟</summary>
    public bool IsQuestion { get; set; }

    /// <summary>پاسخ ادمین به سوال</summary>
    public string? Answer { get; set; }
}

public class CommentCreateDto
{
    private string _authorName = string.Empty;
    private string _content = string.Empty;

    [Required(ErrorMessage = "نام ارسال‌کننده نظر الزامی است")]
    public string AuthorName
    {
        get => _authorName;
        set => _authorName = value;
    }

    /// <summary>نام جایگزین (سازگاری با ورودی EntityCrud — نام موجودیت)</summary>
    public string? CustomerName
    {
        set { if (string.IsNullOrWhiteSpace(_authorName)) _authorName = value ?? string.Empty; }
    }

    public string? AuthorMobile { get; set; }

    [Required(ErrorMessage = "متن نظر الزامی است")]
    public string Content
    {
        get => _content;
        set => _content = value;
    }

    /// <summary>متن جایگزین (سازگاری با ورودی EntityCrud — نام موجودیت)</summary>
    public string? CommentText
    {
        set { if (string.IsNullOrWhiteSpace(_content)) _content = value ?? string.Empty; }
    }

    [Range(1, 5, ErrorMessage = "امتیاز باید بین ۱ تا ۵ ستاره باشد")]
    public int Rating { get; set; } = 5;

    public Guid? PersonalTC { get; set; }

    public Guid? ServiceTC { get; set; }

    /// <summary>عنوان نمونه‌کار مرتبط (خالی = نظر عمومی)</summary>
    [StringLength(150)]
    public string? PortfolioTitle { get; set; }

    /// <summary>آیا «سوال» است؟ (برای سوال امتیاز نادیده گرفته می‌شود)</summary>
    public bool IsQuestion { get; set; }

    /// <summary>وضعیت تأیید — فقط برای ادمین اعمال می‌شود (ورودی ناشناس همیشه در انتظار تأیید)</summary>
    public bool? IsApproved { get; set; }

    /// <summary>پاسخ ادمین — فقط برای ادمین اعمال می‌شود</summary>
    [MaxLength(1000)]
    public string? Answer { get; set; }
}
