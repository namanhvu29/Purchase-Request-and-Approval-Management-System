using Microsoft.EntityFrameworkCore;

namespace PurchaseRequests.Api.Requests;

public sealed class ProductCategory
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
}

public sealed class CatalogItem
{
    public int Id { get; set; }
    public string CategoryCode { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>
/// Danh mục sản phẩm, mặt hàng có sẵn và nhà cung cấp mẫu. Dữ liệu được seed qua migration
/// (HasData), nên Id và mã cố định để migration không đổi giữa các lần build.
/// Danh mục Other không có mặt hàng có sẵn: Requester tự nhập tên hàng.
/// </summary>
public static class ProductCatalog
{
    public const string OtherCode = "OTHER";

    public static readonly ProductCategory[] Categories =
    [
        new() { Code = "STATIONERY", Name = "Stationery", SortOrder = 1 },
        new() { Code = "FURNITURE", Name = "Office Furniture", SortOrder = 2 },
        new() { Code = "COMPUTER", Name = "Computer Accessories", SortOrder = 3 },
        new() { Code = "PRINTING", Name = "Printing Supplies", SortOrder = 4 },
        new() { Code = "PANTRY", Name = "Pantry & Cleaning", SortOrder = 5 },
        new() { Code = "EQUIPMENT", Name = "Office Equipment", SortOrder = 6 },
        new() { Code = OtherCode, Name = "Other", SortOrder = 99 },
    ];

    private static readonly (string Category, string[] Names)[] ItemNames =
    [
        ("STATIONERY", ["A4 paper", "Notebook", "Ballpoint pen", "Pencil", "Highlighter", "Stapler", "Staples",
            "Paper clips", "Sticky notes", "File folder", "Scissors", "Tape"]),
        ("FURNITURE", ["Office desk", "Office chair", "Meeting table", "Filing cabinet", "Bookshelf",
            "Drawer unit", "Whiteboard"]),
        ("COMPUTER", ["Keyboard", "Mouse", "USB flash drive", "Headset", "Webcam", "Monitor", "HDMI cable",
            "External hard drive", "Laptop charger"]),
        ("PRINTING", ["Ink cartridge", "Toner", "Label paper", "Laminating pouch", "Photo paper"]),
        ("PANTRY", ["Drinking water", "Coffee", "Tea", "Paper cups", "Tissues", "Hand soap", "Trash bags",
            "Detergent"]),
        ("EQUIPMENT", ["Printer", "Scanner", "Projector", "Paper shredder", "Calculator", "Desk phone",
            "Extension cord"]),
    ];

    public static readonly CatalogItem[] Items = BuildItems();

    private static CatalogItem[] BuildItems()
    {
        var items = new List<CatalogItem>();
        foreach (var (category, names) in ItemNames)
            foreach (var name in names)
                items.Add(new CatalogItem { Id = items.Count + 1, CategoryCode = category, Name = name });
        return [.. items];
    }

    // Tên và email đều là dữ liệu giả cho demo (đuôi .example không có thật).
    private static readonly (string Category, string Code, string Name, string Email)[] SupplierRows =
    [
        ("STATIONERY", "STA-PAPERLINE", "Paperline Stationery", "sales@paperline.example"),
        ("STATIONERY", "STA-INKWELL", "Inkwell Pens & Paper", "orders@inkwell.example"),
        ("STATIONERY", "STA-CLIPSTAPLE", "Clip & Staple Co.", "hello@clipstaple.example"),
        ("STATIONERY", "STA-BLUEBIRD", "Bluebird Office Supplies", "sales@bluebird.example"),
        ("FURNITURE", "FUR-OAKLINE", "Oakline Furniture", "sales@oakline.example"),
        ("FURNITURE", "FUR-COMFORT", "Comfort Seating Co.", "orders@comfortseating.example"),
        ("FURNITURE", "FUR-VIETWOOD", "Viet Wood Interiors", "contact@vietwood.example"),
        ("COMPUTER", "COM-BYTEHUB", "ByteHub Electronics", "sales@bytehub.example"),
        ("COMPUTER", "COM-NOVATECH", "Nova Tech Supply", "orders@novatech.example"),
        ("COMPUTER", "COM-PIXEL", "Pixel Peripherals", "hello@pixelperipherals.example"),
        ("COMPUTER", "COM-LINKPORT", "LinkPort Accessories", "sales@linkport.example"),
        ("PRINTING", "PRT-PRINTPRO", "PrintPro Supplies", "sales@printpro.example"),
        ("PRINTING", "PRT-TONERMAX", "TonerMax Trading", "orders@tonermax.example"),
        ("PRINTING", "PRT-LABELWORKS", "LabelWorks", "contact@labelworks.example"),
        ("PANTRY", "PAN-GREENLEAF", "Green Leaf Pantry", "sales@greenleaf.example"),
        ("PANTRY", "PAN-CLEANCO", "CleanCo Services", "orders@cleanco.example"),
        ("PANTRY", "PAN-DAILYMART", "Daily Mart Wholesale", "sales@dailymart.example"),
        ("EQUIPMENT", "EQP-OFFICETECH", "OfficeTech Solutions", "sales@officetech.example"),
        ("EQUIPMENT", "EQP-BRIGHT", "Bright Office Equipment", "orders@brightoffice.example"),
        ("EQUIPMENT", "EQP-PROJECTVIEW", "ProjectView Systems", "contact@projectview.example"),
        ("OTHER", "OTH-GENERAL", "General Trading House", "sales@generaltrading.example"),
        ("OTHER", "OTH-EVERYDAY", "Everyday Supplies Co.", "orders@everydaysupplies.example"),
        ("OTHER", "OTH-ONESTOP", "One Stop Procurement", "contact@onestop.example"),
        // Thêm sau để mỗi danh mục có 5 nhà cung cấp; chỉ thêm vào cuối để Id các dòng trên không đổi.
        ("STATIONERY", "STA-NOTEWORTHY", "Noteworthy Paper Goods", "sales@noteworthy.example"),
        ("FURNITURE", "FUR-DESKCRAFT", "DeskCraft Workspace", "sales@deskcraft.example"),
        ("FURNITURE", "FUR-ERGOHOME", "ErgoHome Office", "orders@ergohome.example"),
        ("COMPUTER", "COM-CIRCUITLANE", "Circuit Lane Trading", "sales@circuitlane.example"),
        ("PRINTING", "PRT-INKSPOT", "InkSpot Printing Supplies", "orders@inkspot.example"),
        ("PRINTING", "PRT-PAPERJET", "PaperJet Distribution", "sales@paperjet.example"),
        ("PANTRY", "PAN-FRESHBREW", "Fresh Brew Supplies", "orders@freshbrew.example"),
        ("PANTRY", "PAN-SPARKLE", "Sparkle Cleaning Products", "sales@sparkle.example"),
        ("EQUIPMENT", "EQP-SHREDWELL", "Shredwell Machines", "sales@shredwell.example"),
        ("EQUIPMENT", "EQP-COPYCORE", "CopyCore Equipment", "orders@copycore.example"),
        ("OTHER", "OTH-ALLROUND", "All Round Sourcing", "sales@allround.example"),
        ("OTHER", "OTH-MARKETLINK", "MarketLink Supplies", "orders@marketlink.example"),
    ];

    public static readonly Supplier[] Suppliers = SupplierRows.Select((row, index) => new Supplier
    {
        Id = new Guid($"5eed0000-0000-0000-0000-{index + 1:D12}"),
        CategoryCode = row.Category,
        Code = row.Code,
        Name = row.Name,
        ContactEmail = row.Email,
    }).ToArray();

    private static readonly Dictionary<string, string> NamesByCode =
        Categories.ToDictionary(x => x.Code, x => x.Name);

    public static bool IsCategory(string? code) => code is not null && NamesByCode.ContainsKey(code);

    public static string? CategoryName(string? code) =>
        code is not null && NamesByCode.TryGetValue(code, out var name) ? name : null;

    public static void MapCatalogEndpoints(this WebApplication app)
    {
        app.MapGet("/api/catalog/categories", ListCategories).RequireAuthorization();
    }

    private static async Task<IResult> ListCategories(RequestDbContext db)
    {
        var categories = await db.ProductCategories.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync();
        var items = await db.CatalogItems.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return Results.Ok(categories.Select(c => new CategoryResponse(c.Code, c.Name, c.Code == OtherCode,
            items.Where(i => i.CategoryCode == c.Code).Select(i => new CatalogItemResponse(i.Id, i.Name)).ToList())));
    }
}

public sealed record CatalogItemResponse(int Id, string Name);
public sealed record CategoryResponse(string Code, string Name, bool IsOther, IReadOnlyList<CatalogItemResponse> Items);
