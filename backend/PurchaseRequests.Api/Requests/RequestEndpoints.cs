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
    private static bool CanView(PurchaseRequest item, ClaimsPrincipal user) =>
        item.RequesterId == Actor(user) ||
        (Role(user) == Roles.Approver && item.Status != RequestStatus.Draft) ||
        (Role(user) is Roles.ProcurementOfficer or Roles.FinanceOfficer) &&
        (item.Status is RequestStatus.NeedApproved or RequestStatus.QuotationReturned or
            RequestStatus.QuoteApproved or RequestStatus.Ordered or RequestStatus.PartiallyReceived or
            RequestStatus.Received or RequestStatus.Closed);
    private static bool CanEdit(PurchaseRequest item, ClaimsPrincipal user) =>
        item.RequesterId == Actor(user) && item.Status is RequestStatus.Draft or RequestStatus.Returned;
    private static IResult Bad(string title) => Results.Problem(statusCode: 400, title: title);
    private static IResult Conflict(string title) => Results.Problem(statusCode: 409, title: title);
    private static IResult Forbidden() => Results.Problem(statusCode: 403, title: "Không có quyền với đề xuất này.");

    private static async Task<IResult> List(RequestDbContext db, ClaimsPrincipal user,
        int page = 1, int pageSize = 20, string? status = null)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Bad("page hoặc pageSize không hợp lệ.");
        RequestStatus? filter = null;
        if (status is not null)
        {
            if (!Enum.TryParse<RequestStatus>(status, true, out var parsed) || !Enum.IsDefined(parsed))
                return Bad("Trạng thái lọc không hợp lệ.");
            filter = parsed;
        }
        var actor = Actor(user);
        var role = Role(user);
        var query = db.Requests.AsNoTracking().Where(x => !x.IsDeleted &&
            (x.RequesterId == actor || (role == Roles.Approver && x.Status != RequestStatus.Draft) ||
             (role == Roles.ProcurementOfficer || role == Roles.FinanceOfficer) &&
             (x.Status == RequestStatus.NeedApproved || x.Status == RequestStatus.QuotationReturned ||
              x.Status == RequestStatus.QuoteApproved || x.Status == RequestStatus.Ordered ||
              x.Status == RequestStatus.PartiallyReceived || x.Status == RequestStatus.Received ||
              x.Status == RequestStatus.Closed)));
        if (filter is not null) query = query.Where(x => x.Status == filter);
        var totalCount = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new RequestSummary(x.Id, x.RequesterId, x.Reason,
                x.Status.ToString(), x.Version, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync();
        return Results.Ok(new { items, page, pageSize, totalCount });
    }

    private static async Task<IResult> Create(CreateRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (Role(user) == Roles.Administrator) return Forbidden();
        if (!ValidReason(body.Reason)) return Bad("Lý do mua phải dài từ 1 đến 1000 ký tự.");
        var item = new PurchaseRequest { RequesterId = Actor(user), Reason = body.Reason!.Trim() };
        db.Requests.Add(item);
        Record(db, item, "Created", Actor(user), null, null);
        await db.SaveChangesAsync();
        return Results.Created($"/api/requests/{item.Id}", ToDetail(item));
    }

    private static async Task<IResult> Get(Guid id, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        return item is null || !CanView(item, user) ? Results.NotFound() : Results.Ok(ToDetail(item));
    }

    private static async Task<IResult> Edit(Guid id, EditRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidReason(body.Reason)) return Bad("Lý do mua phải dài từ 1 đến 1000 ký tự.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        item!.Reason = body.Reason!.Trim();
        return await Save(db, item, "ReasonEdited", Actor(user), item.Status);
    }

    private static async Task<IResult> Delete(Guid id, int version, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        if (item is null) return Results.NotFound();
        if (item.RequesterId != Actor(user)) return Forbidden();
        if (item.Status != RequestStatus.Draft) return Conflict("Chỉ xóa được bản nháp.");
        if (item.Version != version) return Conflict("Phiên bản đề xuất đã thay đổi.");
        item.IsDeleted = true;
        return await Save(db, item, "Deleted", Actor(user), item.Status, noContent: true);
    }

    private static async Task<IResult> AddLine(Guid id, LineRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidLine(body.ProductName, body.Quantity)) return Bad("Tên hàng hoặc số lượng không hợp lệ.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        var line = new RequestLine { RequestId = id, ProductName = body.ProductName!.Trim(), Quantity = body.Quantity };
        item!.Lines.Add(line);
        db.RequestLines.Add(line);
        return await Save(db, item, "LineAdded", Actor(user), item.Status, created: true);
    }

    private static async Task<IResult> EditLine(Guid id, Guid lineId, LineRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        if (!ValidLine(body.ProductName, body.Quantity)) return Bad("Tên hàng hoặc số lượng không hợp lệ.");
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        var line = item!.Lines.FirstOrDefault(x => x.Id == lineId);
        if (line is null) return Results.NotFound();
        line.ProductName = body.ProductName!.Trim();
        line.Quantity = body.Quantity;
        return await Save(db, item, "LineEdited", Actor(user), item.Status);
    }

    private static async Task<IResult> DeleteLine(Guid id, Guid lineId, int version, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        var error = EditGuard(item, user, version);
        if (error is not null) return error;
        var line = item!.Lines.FirstOrDefault(x => x.Id == lineId);
        if (line is null) return Results.NotFound();
        item.Lines.Remove(line);
        db.RequestLines.Remove(line);
        return await Save(db, item, "LineDeleted", Actor(user), item.Status);
    }

    private static async Task<IResult> Submit(Guid id, VersionRequest body, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        var error = EditGuard(item, user, body.Version);
        if (error is not null) return error;
        if (item!.Lines.Count == 0) return Conflict("Cần ít nhất một dòng hàng trước khi gửi.");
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
            return Bad("Cần ghi lý do trả lại hoặc từ chối.");
        var item = await Find(db, id);
        if (item is null) return Results.NotFound();
        if (item.RequesterId == Actor(user)) return Forbidden();
        if (item.Status != RequestStatus.Submitted) return Conflict("Đề xuất không ở trạng thái chờ duyệt.");
        if (item.Version != version) return Conflict("Phiên bản đề xuất đã thay đổi.");
        item.Status = target;
        return await Save(db, item, action, Actor(user), RequestStatus.Submitted, reason?.Trim());
    }

    private static async Task<IResult> History(Guid id, RequestDbContext db, ClaimsPrincipal user)
    {
        var item = await Find(db, id);
        if (item is null || !CanView(item, user)) return Results.NotFound();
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
        if (item is null) return Results.NotFound();
        if (item.RequesterId != Actor(user)) return Forbidden();
        if (!CanEdit(item, user)) return Conflict("Chỉ sửa được bản nháp hoặc đề xuất bị trả lại.");
        if (item.Version != version) return Conflict("Phiên bản đề xuất đã thay đổi.");
        return null;
    }

    private static bool ValidReason(string? value) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 1000;
    private static bool ValidLine(string? name, int quantity) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 200 && quantity > 0;

    private static async Task<IResult> Save(RequestDbContext db, PurchaseRequest item, string action,
        string actor, RequestStatus? fromStatus, string? reason = null, bool created = false, bool noContent = false)
    {
        if (item.Status == RequestStatus.Returned && action is "ReasonEdited" or "LineAdded" or "LineEdited" or "LineDeleted")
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
            return Conflict("Đề xuất đã được người khác cập nhật. Hãy tải lại trước khi thử tiếp.");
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
        item.Reason, item.Status.ToString(), item.Version,
        item.Lines.OrderBy(x => x.ProductName).ThenBy(x => x.Id)
            .Select(x => new LineResponse(x.Id, x.ProductName, x.Quantity)).ToList(),
        item.CreatedAtUtc, item.UpdatedAtUtc);
}

public sealed record CreateRequest(string? Reason);
public sealed record EditRequest(string? Reason, int Version);
public sealed record LineRequest(string? ProductName, int Quantity, int Version);
public sealed record VersionRequest(int Version);
public sealed record DecisionRequest(string? Reason, int Version);
public sealed record LineResponse(Guid Id, string ProductName, int Quantity);
public sealed record RequestDetail(Guid Id, string RequesterId, string Reason, string Status, int Version,
    IReadOnlyList<LineResponse> Lines, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record RequestSummary(Guid Id, string RequesterId, string Reason, string Status, int Version,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record HistoryResponse(string Action, string ActorId, string? FromStatus, string ToStatus,
    string? Reason, int Version, DateTime AtUtc, string SnapshotJson);
