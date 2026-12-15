using Microsoft.OpenApi;

namespace PurchaseRequests.Api;

internal static class ApiDocumentation
{
    // Minimal API handlers return IResult, so the generated document cannot infer
    // their concrete success codes or the Problem Details responses.
    private static readonly Dictionary<string, (int Status, string Description)> Success = new()
    {
        ["GET /health"] = (200, "API process health: { status }. This does not check database connectivity."),
        ["POST /api/auth/login"] = (200, "LoginResponse: accessToken, tokenType, expiresAtUtc, user."),
        ["GET /api/auth/me"] = (200, "UserResponse: username, displayName, role."),
        ["GET /api/admin/access-check"] = (200, "{ allowed: true } for an Administrator."),
        ["GET /api/admin/users"] = (200, "Active user accounts, including locked accounts, with isLocked and version; no password hashes."),
        ["GET /api/admin/users/{username}"] = (200, "User account with isLocked and version; no password hash."),
        ["POST /api/admin/users"] = (201, "Created user account and Location header."),
        ["PUT /api/admin/users/{username}"] = (200, "Updated user account; previous tokens are revoked."),
        ["PUT /api/admin/users/{username}/lock"] = (200, "Locked user account; previous tokens are revoked. Requires current version."),
        ["PUT /api/admin/users/{username}/unlock"] = (200, "Unlocked user account; requires current version. Old tokens remain revoked."),
        ["DELETE /api/admin/users/{username}"] = (204, "User account disabled; no response body."),
        ["PUT /api/config/budgets/{monthKey}"] = (200, "MonthlyBudget: monthKey, availableAmount."),
        ["GET /api/config/budgets/current"] = (200, "Current UTC month's remaining budget: monthKey, availableAmount."),
        ["GET /api/requests"] = (200, "Paged request summaries: items, page, pageSize, totalCount."),
        ["POST /api/requests"] = (201, "RequestDetail and Location header for the new draft."),
        ["GET /api/requests/{id}"] = (200, "RequestDetail: request, lines, status, version and timestamps."),
        ["PATCH /api/requests/{id}"] = (200, "Updated RequestDetail."),
        ["DELETE /api/requests/{id}"] = (204, "Draft soft-deleted; no response body."),
        ["PUT /api/requests/{id}/category"] = (200, "RequestDetail with the new category and its replaced lines, saved in one transaction; on any error nothing changes."),
        ["POST /api/requests/{id}/lines"] = (201, "RequestDetail with the added line."),
        ["PATCH /api/requests/{id}/lines/{lineId}"] = (200, "RequestDetail with the updated line."),
        ["DELETE /api/requests/{id}/lines/{lineId}"] = (200, "RequestDetail without the removed line."),
        ["POST /api/requests/{id}/submit"] = (200, "RequestDetail with Submitted status."),
        ["POST /api/requests/{id}/approve-need"] = (200, "RequestDetail with NeedApproved status."),
        ["POST /api/requests/{id}/return"] = (200, "RequestDetail with Returned status."),
        ["POST /api/requests/{id}/reject"] = (200, "RequestDetail with Rejected status."),
        ["GET /api/requests/{id}/history"] = (200, "Array of history events with actor, status transition, version and snapshotJson."),
        ["GET /api/catalog/categories"] = (200, "Product categories in display order, each with code, name, isOther and its catalog items (id, name)."),
        ["GET /api/suppliers"] = (200, "Array of suppliers with categoryCode, optionally filtered by code or name and by category."),
        ["POST /api/suppliers"] = (201, "Created supplier and Location header."),
        ["GET /api/requests/{requestId}/quotations"] = (200, "Array of quotation summaries with calculated totals."),
        ["POST /api/requests/{requestId}/quotations"] = (201, "Created quotation ID and updated request version."),
        ["DELETE /api/requests/{requestId}/quotations/{quoteId}"] = (200, "Updated request version."),
        ["POST /api/requests/{requestId}/quotations/submit"] = (200, "Request ID, QuotationSubmitted status and version; Procurement sends two or three valid quotations to Finance."),
        ["POST /api/requests/{requestId}/quotations/return"] = (200, "Request ID, QuotationReturned status and version."),
        ["POST /api/requests/{requestId}/quotations/reject"] = (200, "Request ID, Rejected status and version."),
        ["GET /api/requests/{requestId}/quotations/compare"] = (200, "Request ID, status, version and quotations sorted by total then lead time."),
        ["POST /api/requests/{requestId}/quotations/{quoteId}/financial-check"] = (200, "Confirmed quote ID, amount and version; an insufficient budget or limit returns QuotationReturned with a reason."),
        ["POST /api/requests/{requestId}/quotations/{quoteId}/approve"] = (200, "Request ID, QuoteApproved status, version, selectedQuotationId and remainingBudget; approval deducts the quotation total atomically."),
        ["POST /api/requests/{requestId}/quotations/import-xml"] = (201, "Created quotation ID, supplier details, updated request version and Location header."),
        ["GET /api/requests/{requestId}/quotations/{quoteId}/export-xml"] = (200, "XSD-valid quotation XML attachment."),
        ["GET /api/requests/{requestId}/order"] = (200, "Order detail with lines, receipts, remaining quantities, handover and document transfer."),
        ["POST /api/requests/{requestId}/order"] = (201, "Created order detail and Location header."),
        ["POST /api/requests/{requestId}/order/receipts"] = (200, "Order detail with the new receipt and updated request status/version."),
        ["POST /api/requests/{requestId}/order/handover"] = (200, "Order detail with signed handover and updated request version."),
        ["POST /api/requests/{requestId}/order/document-transfer"] = (200, "Order detail with document transfer and updated request version."),
        ["POST /api/requests/{requestId}/order/close"] = (200, "Order detail with Closed status and updated request version."),
        ["GET /api/dashboard/fo/summary"] = (200, "FO dashboard KPI summary, charts (orderAmountByDate, requestsByStatus), and categorySummary."),
        ["GET /api/dashboard/fo/details"] = (200, "FO dashboard purchase order line details with allocated tax and shipping."),
        ["GET /api/dashboard/fo/export"] = (200, "UTF-8 CSV export of FO dashboard purchase order line details.")
    };

    private static readonly HashSet<string> ArrayResults =
    [
        "GET /api/requests/{id}/history",
        "GET /api/admin/users",
        "GET /api/suppliers",
        "GET /api/requests/{requestId}/quotations"
    ];

    public static void Describe(string path, string method, OpenApiOperation operation)
    {
        var key = $"{method} {path}";
        if (!Success.TryGetValue(key, out var success)) return;
        if (key == "GET /api/requests" && operation.Parameters is { } requestParameters)
        {
            foreach (var parameter in requestParameters)
                parameter.Description = parameter.Name switch
                {
                    "page" => "One-based page number; default 1.",
                    "pageSize" => "Items per page, 1–100; default 20.",
                    "status" => "Optional request status, case-insensitive.",
                    "search" => "Optional reason or product-name search, case-insensitive, at most 100 characters.",
                    "sortBy" => "createdAtUtc (default), updatedAtUtc, reason or status.",
                    "sortDirection" => "asc or desc (default). Ties use request ID for stable pages.",
                    _ => parameter.Description
                };
        }
        else if (key == "GET /api/suppliers" && operation.Parameters is { } supplierParameters)
        {
            foreach (var parameter in supplierParameters)
                if (parameter.Name == "search")
                    parameter.Description = "Optional code or name search, case-insensitive, at most 100 characters.";
        }
        if (operation.Responses is not { } responses) return;
        responses.Clear();
        var mediaType = key switch
        {
            "GET /api/requests/{requestId}/quotations/{quoteId}/export-xml" => "application/xml",
            "GET /api/dashboard/fo/export" => "text/csv",
            _ => "application/json"
        };
        var isRawText = mediaType != "application/json";
        responses[success.Status.ToString()] = new OpenApiResponse
        {
            Description = success.Description,
            Content = success.Status == 204 ? null : new Dictionary<string, OpenApiMediaType>
            {
                [mediaType] = new()
                {
                    Schema = isRawText
                        ? new OpenApiSchema { Type = JsonSchemaType.String }
                        : ArrayResults.Contains(key)
                        ? new OpenApiSchema { Type = JsonSchemaType.Array, Items = new OpenApiSchema { Type = JsonSchemaType.Object } }
                        : new OpenApiSchema { Type = JsonSchemaType.Object }
                }
            }
        };
        if (path == "/health") return;
        if (path == "/api/auth/login")
        {
            AddProblem(operation, 400, "Malformed or invalid JSON request.");
            AddProblem(operation, 401, "Invalid username or password.");
            return;
        }
        AddProblem(operation, 401, "Missing, expired or invalid Bearer token.");
        AddProblem(operation, 403, "Authenticated user lacks the required role or ownership.");
        if (method is "POST" or "PUT" or "PATCH" or "DELETE" ||
            path is "/api/requests" or "/api/suppliers" ||
            path.StartsWith("/api/dashboard/fo", StringComparison.Ordinal))
            AddProblem(operation, 400, "Invalid JSON, path, query or business input.");
        if (path.Contains("/{id}") || path.Contains("/{requestId}") || path.Contains("/{username}"))
            AddProblem(operation, 404, "Resource is missing or inaccessible.");
        if (method is "POST" or "PUT" or "PATCH" or "DELETE")
            AddProblem(operation, 409, "State, version, duplicate or quantity conflict.");
    }

    private static void AddProblem(OpenApiOperation operation, int status, string description)
    {
        if (operation.Responses is not { } responses) return;
        responses[status.ToString()] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new()
                {
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
                            ["title"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            }
        };
    }
}
