using DataLayer.Entity.BaseEntity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Entity
{
    public class Tbl_SalonSerice : Tbl_BaseEntity, IValidatableObject
    {
        [Display(Name = "سالن زیبایی")]
        [Required(ErrorMessage = "انتخاب سالن الزامی است")]
        public Guid SalonTC { get; set; }
        [Display(Name = "دسته‌بندی خدمت")]
        [Required(ErrorMessage = "انتخاب دسته‌بندی الزامی است")]
        public Guid CategoryTC { get; set; }
        [Display(Name = "نام سرویس")]
        [Required(ErrorMessage = "نام سرویس الزامی است")]
        [MaxLength(150, ErrorMessage = "نام سرویس نمی‌تواند بیشتر از 150 کاراکتر باشد")]
        public required string ServiceName { get; set; }
        [Display(Name = "توضیحات")]
        [MaxLength(1000, ErrorMessage = "توضیحات نمی‌تواند بیشتر از 1000 کاراکتر باشد")]
        public string? Description { get; set; }
        [Display(Name = "قیمت")]
        [Required(ErrorMessage = "قیمت الزامی است")]
        [Range(0, double.MaxValue, ErrorMessage = "قیمت نمی‌تواند منفی باشد")]
        public decimal Price { get; set; }
        [Display(Name = "دسته اصلی")]
        public bool Main { get; set; }
        [Display(Name = "نمونه کار")]
        public string? PortfolioSample { get; set; }

        /// <summary>شروع بازه‌ی غیرفعال‌سازی موقت (خالی = بدون بازه)</summary>
        [Display(Name = "غیرفعال از تاریخ")]
        public DateTime? InactiveFrom { get; set; }

        /// <summary>پایان بازه‌ی غیرفعال‌سازی موقت (خالی = بدون بازه)</summary>
        [Display(Name = "غیرفعال تا تاریخ")]
        public DateTime? InactiveUntil { get; set; }

        /// <summary>آیا خدمت هم‌اکنون در بازه‌ی غیرفعال موقت است؟ (نمایشی — در دیتابیس ذخیره نمی‌شود)</summary>
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool IsTemporarilyInactive => ServiceWindow.IsInInactiveWindow(InactiveFrom, InactiveUntil);

        /// <summary>آیا خدمت هم‌اکنون قابل رزرو است؟ (فعال و خارج از بازه‌ی غیرفعال موقت)</summary>
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool IsBookableNow => IsActive && !IsTemporarilyInactive;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (InactiveFrom is null ^ InactiveUntil is null)
            {
                yield return new ValidationResult(
                    "بازه‌ی غیرفعال‌سازی باید هر دو تاریخ «از» و «تا» را داشته باشد یا هر دو خالی بگذارید.",
                    new[] { nameof(InactiveFrom), nameof(InactiveUntil) });
            }
            else if (InactiveFrom is not null && InactiveUntil is not null && InactiveFrom > InactiveUntil)
            {
                yield return new ValidationResult(
                    "تاریخ شروع بازه‌ی غیرفعالی نمی‌تواند بعد از تاریخ پایان آن باشد.",
                    new[] { nameof(InactiveFrom), nameof(InactiveUntil) });
            }
        }
    }
}
