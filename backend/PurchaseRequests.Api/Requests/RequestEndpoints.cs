using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace PurchaseRequests.Api.Requests;

public static class RequestEndpoints
{
    public static void MapRequestEndpoints(this WebApplication app)
    {
        var routes = app.MapGroup("/api/requests").RequireAuthorization();
        routes.MapGet("", List);
        routes.MapPost("", Create);
        routes.MapGet("/{id:guid}", Get);
        routes.MapPatch("/{id:guid}", Edit);
        routes.MapDelete("/{id:guid}", Delete);
        routes.MapPut("/{id:guid}/category", ChangeCategory);
        routes.MapPost("/{id:guid}/lines", AddLine);
        routes.MapPatch("/{id:guid}/lines/{lineId:guid}", EditLine);
        routes.MapDelete("/{id:guid}/lines/{lineId:guid}", DeleteLine);
        routes.MapPost("/{id:guid}/submit", Submit);
        routes.MapPost("/{id:guid}/approve-need", Approve).RequireAuthorization(Policies.Approver);
        routes.MapPost("/{id:guid}/return", Return).RequireAuthorization(Policies.Approver);
        routes.MapPost("/{id:guid}/reject", Reject).RequireAuthorization(Policies.Approver);
        routes.MapGet("/{id:guid}/history", History);
    }

    private static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static string Role(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role)!;
    internal static async Task<bool> CanView(PurchaseRequest item, ClaimsPrincipal user, RequestDbContext db)
    {
        if (item.RequesterId == Actor(user) || Role(user) == Roles.Approver && item.Status != RequestStatus.Draft)
            return true;
        if (Role(user) is not (Roles.ProcurementOfficer or Roles.FinanceOfficer)) return false;
        if (item.Status == RequestStatus.Rejected)
            return await db.RequestHistory.AnyAsync(x => x.RequestId == item.Id && x.Action == "QuotationsRejected");
        return Role(user) == Roles.ProcurementOfficer
            ? item.Status is RequestStatus.NeedApproved or RequestStatus.QuotationSubmitted or
                RequestStatus.QuotationReturned or RequestStatus.QuoteApproved or RequestStatus.Ordered or
                RequestStatus.PartiallyReceived or RequestStatus.Received or RequestStatus.Closed
            : item.Status is RequestStatus.QuotationSubmitted or RequestStatus.QuotationReturned or
                RequestStatus.QuoteApproved or RequestStatus.Ordered or RequestStatus.PartiallyReceived or
                RequestStatus.Received or RequestStatus.Closed;
    }
    private static bool CanEdit(PurchaseRequest item, ClaimsPrincipal user) =>
        item.RequesterId == Actor(user) && item.Status is RequestStatus.Draft or RequestStatus.Returned;
    private static IResult Bad(string title) => Results.Problem(statusCode: 400, title: title);
    private static IResult Conflict(string title) => Results.Problem(statusCode: 409, title: title);
    private static IResult Forbidden() => Results.Problem(statusCode: 403, title: "Not authorized for this request.");
    private static IResult Missing() => Results.Problem(statusCode: 404, title: "Resource not found.");
    private static IResult TooLarge() => Bad("The combined quantity of the same item is too large.");

    private static async Task<IResult> List(RequestDbContext db, ClaimsPrincipal user,
        int page = 1, int pageSize = 20, string? status = null, string? search = null,
        string sortBy = "createdAtUtc", string sortDirection = "desc")
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Bad("page must be positive and pageSize must be between 1 and 100.");
        if (search?.Trim().Length > 100) return Bad("search must contain at most 100 characters.");
        if (sortBy is not ("createdAtUtc" or "updatedAtUtc" or "reason" or "status") ||
            sortDirection is not ("asc" or "desc"))
            return Bad("Invalid sortBy or sortDirection.");
        RequestStatus? filter = null;
        if (status is not null)
        {
            if (!Enum.TryParse<RequestStatus>(status, true, out var parsed) || !Enum.IsDefined(parsed))
                return Bad("Invalid status filter.");
            filter = parsed;
        }
        var actor = Actor(user);
        var role = Role(user);
        var query = db.Requests.AsNoTracking().Where(x => !x.IsDeleted &&
            (x.RequesterId == actor || (role == Roles.Approver && x.Status != RequestStatus.Draft) ||
             role == Roles.ProcurementOfficer &&
             (x.Status == RequestStatus.NeedApproved || x.Status == RequestStatus.QuotationSubmitted ||
              x.Status == RequestStatus.QuotationReturned ||
              x.Status == RequestStatus.QuoteApproved || x.Status == RequestStatus.Ordered ||
              x.Status == RequestStatus.PartiallyReceived || x.Status == RequestStatus.Received ||
              x.Status == RequestStatus.Closed ||
              x.Status == RequestStatus.Rejected && x.History.Any(h => h.Action == "QuotationsRejected")) ||
             role == Roles.FinanceOfficer &&
             (x.Status == RequestStatus.QuotationSubmitted || x.Status == RequestStatus.QuotationReturned ||
              x.Status == RequestStatus.QuoteApproved ||
              x.Status == RequestStatus.Ordered || x.Status == RequestStatus.PartiallyReceived ||
              x.Status == RequestStatus.Received || x.Status == RequestStatus.Closed ||
              x.Status == RequestStatus.Rejected && x.History.Any(h => h.Action == "QuotationsRejected"))));
        if (filter is not null) query = query.Where(x => x.Status == filter);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Reason.ToLower().Contains(term) ||
                x.Lines.Any(line => line.ProductName.ToLower().Contains(term)));
        }
        var totalCount = await query.CountAsync();
        IOrderedQueryable<PurchaseRequest> sorted = (sortBy, sortDirection) switch
        {
            ("createdAtUtc", "asc") => query.OrderBy(x => x.CreatedAtUtc),
            ("updatedAtUtc", "asc") => query.OrderBy(x => x.UpdatedAtUtc),
            ("updatedAtUtc", _) => query.OrderByDescending(x => x.UpdatedAtUtc),
            ("reason", "asc") => query.OrderBy(x => x.Reason),
            ("reason", _) => query.OrderByDescending(x => x.Reason),
            ("status", "asc") => query.OrderBy(x => x.Status),
            ("status", _) => query.OrderByDescending(x => x.Status),
            _ => query.OrderByDescending(x => x.CreatedAtUtc)
        };
        var rows = await sorted.ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.RequesterId, x.Reason, x.CategoryCode, x.Status, x.Version, x.CreatedAtUtc, x.UpdatedAtUtc })
            .ToListAsync();
        var items = rows.Select(x => new RequestSummary(x.Id, x.RequesterId, x.Reason,
            x.CategoryCode, ProductCatalog.CategoryName(x.CategoryCode),
            x.Status.ToString(), x.Version, x.CreatedAtUtc, x.UpdatedAtUtc)).ToList();
        return Results.Ok(new { items, page, pageSize, totalCount });
    }

    private static async Task<IResult> Create(CreateRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (Role(user) == Roles.Administrator) return Forbidden();
        if (!ValidReason(body.Reason)) return Bad("The purchase reason must be between 1 and 1000 characters.");
        if (!ProductCatalog.IsCategory(body.CategoryCode)) return Bad("Choose a valid product category.");
        var item = new PurchaseRequest { RequesterId = Actor(user), Reason = body.Reason!.Trim(), CategoryCode = body.CategoryCode };
        db.Requests.Add(item);
        Record(db, item, "Created", Actor(user), null, null);
        await db.SaveChangesAsync();
        return Results.Created($"/api/requests/{item.Id}", ToDetail(item));
    }

    private static async Task<IResult> Get(Guid id, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        return item is null || !await CanView(item, user, db) ? Missing() : Results.Ok(ToDetail(item));
    }

    private static async Task<IResult> Edit(Guid id, EditRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidReason(body.Reason)) return Bad("The purchase reason must be between 1 and 1000 characters.");
        if (body.CategoryCode is not null && !ProductCatalog.IsCategory(body.CategoryCode))
            return Bad("Choose a valid product category.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        if (body.CategoryCode is not null && body.CategoryCode != item!.CategoryCode)
        {
            // Mặt hàng có sẵn phải thuộc đúng danh mục, nên đổi danh mục thì phải bỏ chúng trước.
            var itemIds = item.Lines.Where(x => x.CatalogItemId != null).Select(x => x.CatalogItemId!.Value).ToList();
            if (await db.CatalogItems.AnyAsync(x => itemIds.Contains(x.Id) && x.CategoryCode != body.CategoryCode))
                return Conflict("Remove the items of the previous category before changing the category.");
            item.CategoryCode = body.CategoryCode;
        }
        item!.Reason = body.Reason!.Trim();
        return await Save(db, item, "ReasonEdited", Actor(user), item.Status);
    }

    private static async Task<IResult> Delete(Guid id, int version, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        if (item is null) return Missing();
        if (item.RequesterId != Actor(user)) return Forbidden();
        if (item.Status != RequestStatus.Draft) return Conflict("Only draft requests can be deleted.");
        if (item.Version != version) return Conflict("The request version has changed.");
        item.IsDeleted = true;
        return await Save(db, item, "Deleted", Actor(user), item.Status, noContent: true);
    }

    private static async Task<IResult> AddLine(Guid id, LineRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidLine(body)) return Bad("Invalid product name or quantity.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        var (name, lineError) = await ResolveProduct(db, item!, body);
        if (lineError is not null) return lineError;
        var line = new RequestLine { RequestId = id, ProductName = name!, CatalogItemId = body.CatalogItemId, Quantity = body.Quantity };
        item!.Lines.Add(line);
        db.RequestLines.Add(line);
        if (!MergeDuplicateLines(db, item, line)) return TooLarge();
        return await Save(db, item, "LineAdded", Actor(user), item.Status, created: true);
    }

    private static async Task<IResult> EditLine(Guid id, Guid lineId, LineRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidLine(body)) return Bad("Invalid product name or quantity.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        var line = item!.Lines.FirstOrDefault(x => x.Id == lineId);
        if (line is null) return Missing();
        var (name, lineError) = await ResolveProduct(db, item, body);
        if (lineError is not null) return lineError;
        line.ProductName = name!;
        line.CatalogItemId = body.CatalogItemId;
        line.Quantity = body.Quantity;
        if (!MergeDuplicateLines(db, item, line)) return TooLarge();
        return await Save(db, item, "LineEdited", Actor(user), item.Status);
    }

    private static async Task<IResult> DeleteLine(Guid id, Guid lineId, int version, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        var error = EditGuard(item, user, version);
        if (error is not null) return error;
        var line = item!.Lines.FirstOrDefault(x => x.Id == lineId);
        if (line is null) return Missing();
        item.Lines.Remove(line);
        db.RequestLines.Remove(line);
        return await Save(db, item, "LineDeleted", Actor(user), item.Status);
    }

    private static async Task<IResult> Submit(Guid id, VersionRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        if (item!.CategoryCode is null) return Conflict("Choose a product category before submission.");
        if (item.Lines.Count == 0) return Conflict("Add at least one line item before submission.");
        var before = item.Status;
        item.Status = RequestStatus.Submitted;
        return await Save(db, item, "Submitted", Actor(user), before);
    }

    private static Task<IResult> Approve(Guid id, VersionRequest body, RequestDbContext db, ClaimsPrincipal user) =>
        Decide(id, body.Version, null, RequestStatus.NeedApproved, "NeedApproved", db, user);
    private static Task<IResult> Return(Guid id, DecisionRequest body, RequestDbContext db, ClaimsPrincipal user) =>
        Decide(id, body.Version, body.Reason, RequestStatus.Returned, "Returned", db, user);
    private static Task<IResult> Reject(Guid id, DecisionRequest body, RequestDbContext db, ClaimsPrincipal user) =>
        Decide(id, body.Version, body.Reason, RequestStatus.Rejected, "Rejected", db, user);

    private static async Task<IResult> Decide(Guid id, int version, string? reason, RequestStatus target,
        string action, RequestDbContext db, ClaimsPrincipal user)
    {
        if (target != RequestStatus.NeedApproved && !ValidReason(reason))
            return Bad("A reason is required when returning or rejecting a request.");
        var item = await Find(db, id);
        if (item is null) return Missing();
        if (item.RequesterId == Actor(user)) return Forbidden();
        if (item.Status != RequestStatus.Submitted) return Conflict("The request is not awaiting approval.");
        if (item.Version != version) return Conflict("The request version has changed.");
        item.Status = target;
        return await Save(db, item, action, Actor(user), RequestStatus.Submitted, reason?.Trim());
    }

    private static async Task<IResult> History(Guid id, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        if (item is null || !await CanView(item, user, db)) return Missing();
        var events = await db.RequestHistory.AsNoTracking().Where(x => x.RequestId == id)
            .OrderBy(x => x.AtUtc).ThenBy(x => x.Version)
            .Select(x => new HistoryResponse(x.Action, x.ActorId,
                x.FromStatus == null ? null : x.FromStatus.ToString(), x.ToStatus.ToString(),
                x.Reason, x.Version, x.AtUtc, x.SnapshotJson)).ToListAsync();
        return Results.Ok(events);
    }

    private static Task<PurchaseRequest?> Find(RequestDbContext db, Guid id) =>
        db.Requests.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

    private static IResult? EditGuard(PurchaseRequest? item, ClaimsPrincipal user, int version)
    {
        if (item is null) return Missing();
        if (item.RequesterId != Actor(user)) return Forbidden();
        if (!CanEdit(item, user)) return Conflict("Only draft or returned requests can be edited.");
        if (item.Version != version) return Conflict("The request version has changed.");
        return null;
    }

    private static bool ValidReason(string? value) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 1000;
    private static bool ValidLine(LineRequest body) => ValidLine(body.ProductName, body.CatalogItemId, body.Quantity);
    private static bool ValidLine(string? productName, int? catalogItemId, int quantity) =>
        quantity > 0 && (catalogItemId is not null ||
            !string.IsNullOrWhiteSpace(productName) && productName.Trim().Length <= 200);

    /// <summary>
    /// Mặt hàng có sẵn phải thuộc danh mục của đề xuất và lấy tên từ danh mục; không chọn mặt hàng
    /// có sẵn nghĩa là hàng Other, Requester tự nhập tên (danh mục Other chỉ có loại này).
    /// </summary>
    private static Task<(string? Name, IResult? Error)> ResolveProduct(RequestDbContext db,
        PurchaseRequest item, LineRequest body) =>
        ResolveProduct(db, item.CategoryCode, body.ProductName, body.CatalogItemId);

    private static async Task<(string? Name, IResult? Error)> ResolveProduct(RequestDbContext db,
        string? categoryCode, string? productName, int? catalogItemId)
    {
        if (catalogItemId is null) return (CollapseSpaces(productName!), null);
        var catalogItem = await db.CatalogItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == catalogItemId);
        if (catalogItem is null || catalogItem.CategoryCode != categoryCode)
            return (null, Bad("The item does not belong to the request's category."));
        return (catalogItem.Name, null);
    }

    /// <summary>
    /// Đổi danh mục và thay toàn bộ mặt hàng trong một lần lưu. Mọi dòng được kiểm tra trước, rồi
    /// danh mục và các dòng mới được ghi bằng một SaveChanges (một giao dịch): nếu có lỗi ở bất kỳ
    /// bước nào thì danh mục và mặt hàng đã lưu trước đó vẫn giữ nguyên để người dùng thử lại.
    /// </summary>
    private static async Task<IResult> ChangeCategory(Guid id, ChangeCategoryRequest body, RequestDbContext db,
        ClaimsPrincipal user)
    {
        if (!ProductCatalog.IsCategory(body.CategoryCode)) return Bad("Choose a valid product category.");
        if (body.Lines is null || body.Lines.Count == 0) return Bad("Add at least one line item.");
        if (body.Lines.Any(x => x is null || !ValidLine(x.ProductName, x.CatalogItemId, x.Quantity)))
            return Bad("Invalid product name or quantity.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;

        var lines = new List<RequestLine>();
        foreach (var input in body.Lines)
        {
            var (name, lineError) = await ResolveProduct(db, body.CategoryCode, input.ProductName, input.CatalogItemId);
            if (lineError is not null) return lineError;
            lines.Add(new RequestLine { RequestId = id, ProductName = name!, CatalogItemId = input.CatalogItemId, Quantity = input.Quantity });
        }

        var before = item!.CategoryCode;
        db.RequestLines.RemoveRange(item.Lines);
        item.Lines.Clear();
        item.Lines.AddRange(lines);
        db.RequestLines.AddRange(lines);
        if (!MergeDuplicateLines(db, item, null)) return TooLarge();
        item.CategoryCode = body.CategoryCode;
        if (before == body.CategoryCode)
            return await Save(db, item, "LinesReplaced", Actor(user), item.Status);
        return await Save(db, item, "CategoryChanged", Actor(user), item.Status,
            before is null ? null : $"{ProductCatalog.CategoryName(before)} → {ProductCatalog.CategoryName(body.CategoryCode)}");
    }

    /// <summary>Tên hàng Other: bỏ khoảng trắng đầu/cuối và gộp nhiều khoảng trắng liền nhau thành một.</summary>
    internal static string CollapseSpaces(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Khóa để nhận ra cùng một mặt hàng: mặt hàng có sẵn so theo mã (CatalogItemId); hàng Other chỉ so
    /// với hàng Other, theo tên đã bỏ khoảng trắng thừa và không phân biệt hoa/thường.
    /// </summary>
    internal static string LineKey(RequestLine line) => line.CatalogItemId is int itemId
        ? $"item:{itemId}"
        : $"other:{CollapseSpaces(line.ProductName).ToLowerInvariant()}";

    /// <summary>
    /// Gộp các dòng cùng mặt hàng thành một dòng và cộng số lượng, để màn báo giá chỉ cần một đơn giá
    /// cho mỗi mặt hàng. Dòng được giữ là dòng đã có sẵn: dòng vừa thêm/vừa sửa (<paramref name="touched"/>)
    /// được cộng vào dòng kia rồi bỏ đi. Trả về false nếu tổng số lượng vượt giới hạn kiểu int.
    /// </summary>
    private static bool MergeDuplicateLines(RequestDbContext db, PurchaseRequest item, RequestLine? touched)
    {
        foreach (var group in item.Lines.GroupBy(LineKey).Where(g => g.Count() > 1).ToList())
        {
            var ordered = group.OrderBy(x => ReferenceEquals(x, touched) ? 1 : 0).ToList();
            var total = ordered.Sum(x => (long)x.Quantity);
            if (total > int.MaxValue) return false;
            var kept = ordered[0];
            kept.Quantity = (int)total;
            foreach (var extra in ordered.Skip(1))
            {
                item.Lines.Remove(extra);
                db.RequestLines.Remove(extra);
            }
        }
        return true;
    }

    private static async Task<IResult> Save(RequestDbContext db, PurchaseRequest item, string action,
        string actor, RequestStatus? fromStatus, string? reason = null, bool created = false, bool noContent = false)
    {
        if (item.Status == RequestStatus.Returned && action is "ReasonEdited" or "CategoryChanged" or "LinesReplaced" or "LineAdded" or "LineEdited" or "LineDeleted")
        {
            var check = await db.QuoteFinancialChecks.FirstOrDefaultAsync(x => x.RequestId == item.Id);
            if (check is not null) db.QuoteFinancialChecks.Remove(check);
        }
        item.Version++;
        item.UpdatedAtUtc = DateTime.UtcNow;
        Record(db, item, action, actor, fromStatus, reason);
        try
        {
            await db.SaveChangesAsync();
            if (noContent) return Results.NoContent();
            return created ? Results.Created($"/api/requests/{item.Id}", ToDetail(item)) : Results.Ok(ToDetail(item));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Another user has updated this request. Reload it before trying again.");
        }
    }

    private static void Record(RequestDbContext db, PurchaseRequest item, string action,
        string actor, RequestStatus? fromStatus, string? reason)
    {
        db.RequestHistory.Add(new RequestHistory
        {
            RequestId = item.Id, Action = action, ActorId = actor, FromStatus = fromStatus,
            ToStatus = item.Status, Reason = reason, Version = item.Version,
            SnapshotJson = JsonSerializer.Serialize(ToDetail(item))
        });
    }

    private static RequestDetail ToDetail(PurchaseRequest item) => new(item.Id, item.RequesterId,
        item.Reason, item.CategoryCode, ProductCatalog.CategoryName(item.CategoryCode), item.Status.ToString(), item.Version,
        item.Lines.OrderBy(x => x.ProductName).ThenBy(x => x.Id)
            .Select(x => new LineResponse(x.Id, x.ProductName, x.CatalogItemId, x.Quantity)).ToList(),
        item.CreatedAtUtc, item.UpdatedAtUtc);
}

public sealed record CreateRequest(string? Reason, string? CategoryCode);
/// <summary>CategoryCode null nghĩa là giữ danh mục hiện tại.</summary>
public sealed record EditRequest(string? Reason, int Version, string? CategoryCode = null);
/// <summary>CatalogItemId null nghĩa là hàng Other, khi đó ProductName bắt buộc.</summary>
public sealed record LineRequest(string? ProductName, int Quantity, int Version, int? CatalogItemId = null);
public sealed record CategoryLineInput(string? ProductName, int? CatalogItemId, int Quantity);
/// <summary>Danh mục mới và toàn bộ mặt hàng của đề xuất sau khi đổi (thay thế các dòng cũ).</summary>
public sealed record ChangeCategoryRequest(string? CategoryCode, List<CategoryLineInput>? Lines, int Version);
public sealed record VersionRequest(int Version);
public sealed record DecisionRequest(string? Reason, int Version);
public sealed record LineResponse(Guid Id, string ProductName, int? CatalogItemId, int Quantity);
public sealed record RequestDetail(Guid Id, string RequesterId, string Reason, string? CategoryCode,
    string? CategoryName, string Status, int Version,
    IReadOnlyList<LineResponse> Lines, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record RequestSummary(Guid Id, string RequesterId, string Reason, string? CategoryCode,
    string? CategoryName, string Status, int Version,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record HistoryResponse(string Action, string ActorId, string? FromStatus, string ToStatus,
    string? Reason, int Version, DateTime AtUtc, string SnapshotJson);
