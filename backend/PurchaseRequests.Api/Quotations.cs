using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api.Quotations;

public static class QuotationEndpoints
{
    public static void MapQuotationEndpoints(this WebApplication app)
    {
        var suppliers = app.MapGroup("/api/suppliers").RequireAuthorization();
        suppliers.MapGet("", ListSuppliers);
        suppliers.MapPost("", CreateSupplier).RequireAuthorization(Policies.ProcurementOfficer);
        app.MapPut("/api/config/budgets/{monthKey:int}", SetBudget).RequireAuthorization(Policies.Administrator);
        app.MapGet("/api/config/budgets/current", GetCurrentBudget).RequireAuthorization(Policies.BudgetReader);
        app.MapPut("/api/config/approval-limits/{approverId}", SetLimit).RequireAuthorization(Policies.Administrator);
        var quotes = app.MapGroup("/api/requests/{requestId:guid}").RequireAuthorization();
        quotes.MapGet("/quotations", ListQuotations);
        quotes.MapPost("/quotations", CreateQuotation).RequireAuthorization(Policies.ProcurementOfficer);
        quotes.MapDelete("/quotations/{quoteId:guid}", DeleteQuotation).RequireAuthorization(Policies.ProcurementOfficer);
        quotes.MapPost("/quotations/submit", SubmitQuotations).RequireAuthorization(Policies.ProcurementOfficer);
        quotes.MapPost("/quotations/return", ReturnQuotations).RequireAuthorization(Policies.FinanceOfficer);
        quotes.MapPost("/quotations/reject", RejectQuotations).RequireAuthorization(Policies.FinanceOfficer);
        quotes.MapGet("/quotations/compare", Compare);
        quotes.MapPost("/quotations/{quoteId:guid}/financial-check", FinancialCheck).RequireAuthorization(Policies.FinanceOfficer);
        quotes.MapPost("/quotations/{quoteId:guid}/approve", Approve).RequireAuthorization(Policies.FinanceOfficer);
        quotes.MapQuotationXmlEndpoints();
    }

    static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    static string Role(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role)!;
    static IResult Bad(string message) => Results.Problem(statusCode: 400, title: message);
    static IResult Conflict(string message) => Results.Problem(statusCode: 409, title: message);
    static IResult Forbidden() => Results.Problem(statusCode: 403, title: "Not authorized for this request.");
    static IResult Missing() => Results.Problem(statusCode: 404, title: "Resource not found.");

    static async Task<IResult> ListSuppliers(RequestDbContext db, string? search = null, string? category = null)
    {
        if (search?.Trim().Length > 100) return Bad("search must contain at most 100 characters.");
        if (category is not null && !ProductCatalog.IsCategory(category)) return Bad("Invalid category filter.");
        var query = db.Suppliers.AsNoTracking();
        if (category is not null) query = query.Where(x => x.CategoryCode == category);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(term) || x.Code.ToLower().Contains(term));
        }
        return Results.Ok(await query.OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync());
    }

    static async Task<IResult> SetBudget(int monthKey, MoneyInput input, RequestDbContext db)
    {
        if (monthKey / 100 is < 2000 or > 2100 || monthKey % 100 is < 1 or > 12 || input.Amount < 0)
            return Bad("Invalid month or budget.");
        var budget = await db.MonthlyBudgets.FindAsync(monthKey);
        if (budget is null) { budget = new MonthlyBudget { MonthKey = monthKey }; db.MonthlyBudgets.Add(budget); }
        budget.AvailableAmount = input.Amount;
        await db.SaveChangesAsync();
        return Results.Ok(budget);
    }

    static async Task<IResult> GetCurrentBudget(RequestDbContext db)
    {
        var now = DateTime.UtcNow;
        var monthKey = now.Year * 100 + now.Month;
        var budget = await db.MonthlyBudgets.AsNoTracking().FirstOrDefaultAsync(x => x.MonthKey == monthKey);
        return budget is null ? Missing() : Results.Ok(budget);
    }

    static async Task<IResult> SetLimit(string approverId, MoneyInput input, RequestDbContext db)
    {
        if (string.IsNullOrWhiteSpace(approverId) || approverId.Length > 100 || input.Amount <= 0)
            return Bad("Invalid approver or limit.");
        var limit = await db.ApprovalLimits.FindAsync(approverId);
        if (limit is null) { limit = new ApprovalLimit { ApproverId = approverId }; db.ApprovalLimits.Add(limit); }
        limit.MaximumAmount = input.Amount;
        await db.SaveChangesAsync();
        return Results.Ok(limit);
    }

    static async Task<IResult> CreateSupplier(SupplierInput input, RequestDbContext db)
    {
        if (string.IsNullOrWhiteSpace(input.Code) || input.Code.Trim().Length > 50 ||
            string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 200)
            return Bad("Supplier code and name are required.");
        if (!ProductCatalog.IsCategory(input.CategoryCode)) return Bad("Choose a valid product category for the supplier.");
        var code = input.Code.Trim();
        if (await db.Suppliers.AnyAsync(x => x.Code == code)) return Conflict("Supplier code already exists.");
        var supplier = new Supplier { Code = code, Name = input.Name.Trim(), ContactEmail = input.ContactEmail?.Trim(),
            CategoryCode = input.CategoryCode! };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();
        return Results.Created($"/api/suppliers/{supplier.Id}", supplier);
    }

    internal const string SupplierCategoryMismatch = "The supplier does not belong to the request's category.";

    /// <summary>Đề xuất tạo trước khi có danh mục (CategoryCode null) nhận mọi nhà cung cấp.</summary>
    internal static bool SupplierMatchesCategory(Supplier supplier, PurchaseRequest request) =>
        request.CategoryCode is null || supplier.CategoryCode == request.CategoryCode;

    static async Task<IResult> ListQuotations(Guid requestId, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (!await RequestEndpoints.CanView(request, user, db)) return Missing();
        var quotes = await db.Quotations.AsNoTracking().Include(x => x.Supplier).Include(x => x.Lines)
            .Where(x => x.RequestId == requestId).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).ToListAsync();
        return Results.Ok(quotes.Select(x => Summary(x, request, null)));
    }

    static async Task<IResult> CreateQuotation(Guid requestId, QuotationInput input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.Include(x => x.Lines).Include(x => x.Quotations)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status is not (RequestStatus.NeedApproved or RequestStatus.QuotationReturned)) return Conflict("Needs must be approved before quotations can be added.");
        if (request.Version != input.Version) return Conflict("Request version has changed.");
        if (request.Quotations.Count >= 3) return Conflict("At most three quotations are allowed.");
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == input.SupplierId);
        if (supplier is null) return Bad("Unknown supplier.");
        if (!SupplierMatchesCategory(supplier, request)) return Bad(SupplierCategoryMismatch);
        if (request.Quotations.Any(x => x.SupplierId == input.SupplierId)) return Conflict("Supplier already quoted.");
        if (input.ValidUntil < DateOnly.FromDateTime(DateTime.UtcNow) ||
            input.LeadTimeDays < 0 || input.ShippingFee < 0 || input.TaxRate is < 0 or > 100 ||
            input.Currency != "VND" || input.Lines is null || input.Lines.Count != request.Lines.Count ||
            input.Lines.Select(x => x.RequestLineId).Distinct().Count() != request.Lines.Count ||
            input.Lines.Any(x => x.UnitPrice <= 0 || decimal.Round(x.UnitPrice, 2) != x.UnitPrice) ||
            input.Lines.Select(x => x.RequestLineId).Except(request.Lines.Select(x => x.Id)).Any())
            return Bad("Invalid quotation fields or lines.");
        var quote = new Quotation {
            RequestId = requestId, SupplierId = input.SupplierId, Currency = input.Currency,
            ValidUntil = input.ValidUntil, LeadTimeDays = input.LeadTimeDays,
            ShippingFee = input.ShippingFee, TaxRate = input.TaxRate,
            Lines = input.Lines.Select(x => new QuotationLine { RequestLineId = x.RequestLineId, UnitPrice = x.UnitPrice }).ToList()
        };
        db.Quotations.Add(quote);
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = "QuotationAdded", FromStatus = request.Status, ToStatus = request.Status,
            Version = request.Version, SnapshotJson = JsonSerializer.Serialize(new { quote.Id, quote.SupplierId }) });
        await db.SaveChangesAsync();
        return Results.Created($"/api/requests/{requestId}/quotations/{quote.Id}", new { quote.Id, request.Version });
    }

    static async Task<IResult> DeleteQuotation(Guid requestId, Guid quoteId, int version,
        RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status is not (RequestStatus.NeedApproved or RequestStatus.QuotationReturned) || request.Version != version)
            return Conflict("Request state or version has changed.");
        var quote = await db.Quotations.FirstOrDefaultAsync(x => x.Id == quoteId && x.RequestId == requestId);
        if (quote is null) return Missing();
        db.Quotations.Remove(quote);
        var check = await db.QuoteFinancialChecks.FirstOrDefaultAsync(x => x.RequestId == requestId);
        if (check is not null) db.QuoteFinancialChecks.Remove(check);
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = "QuotationDeleted", FromStatus = request.Status, ToStatus = request.Status,
            Version = request.Version, SnapshotJson = JsonSerializer.Serialize(new { quoteId }) });
        await db.SaveChangesAsync();
        return Results.Ok(new { request.Version });
    }

    static async Task<IResult> Compare(Guid requestId, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.AsNoTracking().Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (!await RequestEndpoints.CanView(request, user, db)) return Missing();
        var quotes = await db.Quotations.AsNoTracking().Include(x => x.Supplier).Include(x => x.Lines)
            .Where(x => x.RequestId == requestId).ToListAsync();
        return Results.Ok(new { requestId, status = request.Status.ToString(), request.Version,
            quotations = quotes.Select(x => Summary(x, request, null))
                .OrderBy(x => x.GrandTotal).ThenBy(x => x.LeadTimeDays).ThenBy(x => x.Id).ToList() });
    }

    static async Task<IResult> SubmitQuotations(Guid requestId, VersionRequest input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status is not (RequestStatus.NeedApproved or RequestStatus.QuotationReturned) || request.Version != input.Version)
            return Conflict("Request state or version has changed.");
        var quotes = await db.Quotations.Include(x => x.Lines).Where(x => x.RequestId == requestId).ToListAsync();
        var requestLineIds = await db.RequestLines.Where(x => x.RequestId == requestId).Select(x => x.Id).ToListAsync();
        if (quotes.Count is < 2 or > 3 || quotes.Any(x => x.ValidUntil < DateOnly.FromDateTime(DateTime.UtcNow) ||
            x.Lines.Count != requestLineIds.Count ||
            x.Lines.Select(line => line.RequestLineId).Except(requestLineIds).Any()))
            return Conflict("Two or three valid quotations are required.");
        var previous = request.Status;
        request.Status = RequestStatus.QuotationSubmitted;
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = previous == RequestStatus.NeedApproved ? "QuotationsSubmitted" : "QuotationsResubmitted",
            FromStatus = previous, ToStatus = request.Status, Version = request.Version,
            SnapshotJson = JsonSerializer.Serialize(new { quotationIds = quotes.Select(x => x.Id).OrderBy(x => x).ToList() }) });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("Request version has changed."); }
        return Results.Ok(new { request.Id, status = request.Status.ToString(), request.Version });
    }

    static Task<IResult> ReturnQuotations(Guid requestId, DecisionRequest input, RequestDbContext db, ClaimsPrincipal user) =>
        DecideQuotations(requestId, input, RequestStatus.QuotationReturned, "QuotationsReturned", db, user);

    static Task<IResult> RejectQuotations(Guid requestId, DecisionRequest input, RequestDbContext db, ClaimsPrincipal user) =>
        DecideQuotations(requestId, input, RequestStatus.Rejected, "QuotationsRejected", db, user);

    static async Task<IResult> DecideQuotations(Guid requestId, DecisionRequest input, RequestStatus target,
        string action, RequestDbContext db, ClaimsPrincipal user)
    {
        if (string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Trim().Length > 1000)
            return Bad("A reason is required.");
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status != RequestStatus.QuotationSubmitted || request.Version != input.Version)
            return Conflict("Request state or version has changed.");
        if (request.RequesterId == Actor(user)) return Forbidden();
        var check = await db.QuoteFinancialChecks.FirstOrDefaultAsync(x => x.RequestId == requestId);
        if (check is not null) db.QuoteFinancialChecks.Remove(check);
        request.Status = target;
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = action, FromStatus = RequestStatus.QuotationSubmitted, ToStatus = target,
            Reason = input.Reason.Trim(), Version = request.Version, SnapshotJson = "{}" });
        await db.SaveChangesAsync();
        return Results.Ok(new { request.Id, status = request.Status.ToString(), request.Version });
    }

    static QuoteSummary Summary(Quotation quote, PurchaseRequest request, string? note)
    {
        var subtotal = quote.Lines.Sum(line => line.UnitPrice * request.Lines.Single(x => x.Id == line.RequestLineId).Quantity);
        var tax = decimal.Round(subtotal * quote.TaxRate / 100, 2, MidpointRounding.AwayFromZero);
        return new QuoteSummary(quote.Id, quote.SupplierId, quote.Supplier.Name, quote.ValidUntil,
            quote.LeadTimeDays, subtotal, tax, quote.ShippingFee, subtotal + tax + quote.ShippingFee,
            quote.Id == request.SelectedQuotationId, note);
    }

    static async Task<IResult> FinancialCheck(Guid requestId, Guid quoteId, FinancialCheckInput input,
        RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status != RequestStatus.QuotationSubmitted || request.Version != input.Version)
            return Conflict("Request state or version has changed.");
        var quote = await db.Quotations.Include(x => x.Lines).Include(x => x.Supplier)
            .FirstOrDefaultAsync(x => x.Id == quoteId && x.RequestId == requestId);
        if (quote is null) return Missing();
        var monthKey = DateTime.UtcNow.Year * 100 + DateTime.UtcNow.Month;
        var budget = await db.MonthlyBudgets.FindAsync(monthKey);
        if (budget is null) return Conflict("Monthly budget is not configured.");
        var needApprover = await db.RequestHistory.AsNoTracking().Where(x => x.RequestId == requestId && x.Action == "NeedApproved")
            .OrderByDescending(x => x.Version).Select(x => x.ActorId).FirstOrDefaultAsync();
        var limit = needApprover is null ? null : await db.ApprovalLimits.FindAsync(needApprover);
        if (limit is null) return Conflict("Approval limit is not configured.");
        var amount = Summary(quote, request, null).GrandTotal;
        if (amount > budget.AvailableAmount || amount > limit.MaximumAmount)
        {
            var previousCheck = await db.QuoteFinancialChecks.FirstOrDefaultAsync(x => x.RequestId == requestId);
            if (previousCheck is not null) db.QuoteFinancialChecks.Remove(previousCheck);
            request.Status = RequestStatus.QuotationReturned;
            request.Version++;
            request.UpdatedAtUtc = DateTime.UtcNow;
            db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
                Action = "QuotationsReturned", FromStatus = RequestStatus.QuotationSubmitted, ToStatus = RequestStatus.QuotationReturned,
                Reason = amount > budget.AvailableAmount ? "Insufficient monthly budget." : "Approval limit exceeded.",
                Version = request.Version, SnapshotJson = JsonSerializer.Serialize(new { quoteId, amount }) });
            await db.SaveChangesAsync();
            return Results.Ok(new { request.Id, status = request.Status.ToString(), request.Version,
                reason = amount > budget.AvailableAmount ? "Insufficient monthly budget." : "Approval limit exceeded." });
        }
        var check = await db.QuoteFinancialChecks.FirstOrDefaultAsync(x => x.RequestId == requestId);
        if (check is null) { check = new QuoteFinancialCheck { RequestId = requestId }; db.QuoteFinancialChecks.Add(check); }
        check.QuotationId = quoteId;
        check.ConfirmedBy = Actor(user);
        check.AvailableBudget = budget.AvailableAmount;
        check.ApprovalLimit = limit.MaximumAmount;
        check.ConfirmedAtUtc = DateTime.UtcNow;
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = "BudgetConfirmed", FromStatus = request.Status, ToStatus = request.Status,
            Version = request.Version, SnapshotJson = JsonSerializer.Serialize(new { quoteId, amount }) });
        await db.SaveChangesAsync();
        return Results.Ok(new { request.Version, quoteId, amount });
    }

    static async Task<IResult> Approve(Guid requestId, Guid quoteId, VersionRequest input,
        RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.RequesterId == Actor(user)) return Forbidden();
        if (request.Status != RequestStatus.QuotationSubmitted || request.Version != input.Version)
            return Conflict("Request state or version has changed.");
        var quotes = await db.Quotations.Include(x => x.Lines).Include(x => x.Supplier)
            .Where(x => x.RequestId == requestId).ToListAsync();
        if (quotes.Count is < 2 or > 3 || quotes.Any(x => x.ValidUntil < DateOnly.FromDateTime(DateTime.UtcNow) ||
            x.Lines.Count != request.Lines.Count ||
            x.Lines.Select(line => line.RequestLineId).Except(request.Lines.Select(line => line.Id)).Any()))
            return Conflict("Two or three valid quotations are required.");
        var quote = quotes.FirstOrDefault(x => x.Id == quoteId);
        if (quote is null) return Missing();
        var check = await db.QuoteFinancialChecks.AsNoTracking().FirstOrDefaultAsync(x => x.RequestId == requestId);
        var amount = Summary(quote, request, null).GrandTotal;
        var monthKey = DateTime.UtcNow.Year * 100 + DateTime.UtcNow.Month;
        var currentBudget = await db.MonthlyBudgets.FindAsync(monthKey);
        var needApprover = await db.RequestHistory.AsNoTracking().Where(x => x.RequestId == requestId && x.Action == "NeedApproved")
            .OrderByDescending(x => x.Version).Select(x => x.ActorId).FirstOrDefaultAsync();
        var currentLimit = needApprover is null ? null : await db.ApprovalLimits.FindAsync(needApprover);
        if (check is null || check.QuotationId != quoteId || currentBudget is null || currentLimit is null ||
            amount > currentBudget.AvailableAmount || amount > currentLimit.MaximumAmount ||
            amount > check.AvailableBudget || amount > check.ApprovalLimit)
            return Conflict("Finance confirmation and approval authority are required for this quotation.");
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Conditional update prevents two approvals from spending the same balance.
        var deducted = await db.MonthlyBudgets
            .Where(x => x.MonthKey == monthKey && x.AvailableAmount >= amount)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.AvailableAmount, x => x.AvailableAmount - amount));
        if (deducted != 1) return Conflict("Monthly budget is no longer sufficient for this quotation.");
        request.SelectedQuotationId = quoteId;
        request.Status = RequestStatus.QuoteApproved;
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory { RequestId = requestId, ActorId = Actor(user),
            Action = "QuoteApproved", FromStatus = RequestStatus.QuotationSubmitted, ToStatus = request.Status,
            Version = request.Version, SnapshotJson = JsonSerializer.Serialize(new { quoteId, amount }) });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("Request version has changed."); }
        await transaction.CommitAsync();
        return Results.Ok(new { request.Id, status = request.Status.ToString(), request.Version,
            selectedQuotationId = quoteId, remainingBudget = currentBudget.AvailableAmount - amount });
    }
}

public sealed record SupplierInput(string? Code, string? Name, string? ContactEmail, string? CategoryCode);
public sealed record QuotationLineInput(Guid RequestLineId, decimal UnitPrice);
public sealed record QuotationInput(Guid SupplierId, string Currency, DateOnly ValidUntil,
    int LeadTimeDays, decimal ShippingFee, decimal TaxRate, List<QuotationLineInput>? Lines, int Version);
public sealed record FinancialCheckInput(int Version);
public sealed record MoneyInput(decimal Amount);
public sealed record QuoteSummary(Guid Id, Guid SupplierId, string SupplierName, DateOnly ValidUntil,
    int LeadTimeDays, decimal Subtotal, decimal TaxAmount, decimal ShippingFee, decimal GrandTotal,
    bool IsSelected, string? Note);
