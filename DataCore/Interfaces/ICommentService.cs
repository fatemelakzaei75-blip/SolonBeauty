using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataCore.Models.Common;
using DataCore.Models.ViewModels;
using DataLayer.Entity;

namespace DataCore.Interfaces;

public interface ICommentService
{
    Task<List<Tbl_Comment>> GetApprovedCommentsAsync(Guid? personalTc = null, Guid? serviceTc = null, CancellationToken ct = default);

    Task<PagedResult<Tbl_Comment>> GetPagedCommentsAsync(PaginationParams pagination, bool? approvedOnly = null, CancellationToken ct = default);

    /// <summary>همه‌ی نظرات از جمله در انتظار تأیید (مخصوص ادمین)</summary>
    Task<List<Tbl_Comment>> GetAllCommentsAsync(CancellationToken ct = default);

    /// <summary>ویرایش نظر/سوال — متن، وضعیت تأیید و پاسخ ادمین (مخصوص ادمین)</summary>
    Task<bool> UpdateCommentAsync(Guid tc, Tbl_Comment updated, CancellationToken ct = default);

    Task<Tbl_Comment> AddCommentAsync(CommentCreateDto dto, CancellationToken ct = default);

    Task<bool> ApproveCommentAsync(Guid tc, CancellationToken ct = default);

    Task<bool> DeleteCommentAsync(Guid tc, CancellationToken ct = default);
}
