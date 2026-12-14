using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PurchaseRequests.Api.Requests;

public sealed class RequestDbContextFactory : IDesignTimeDbContextFactory<RequestDbContext>
{
    public RequestDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__PurchaseRequests")
            ?? "Host=127.0.0.1;Database=ssi03";
        var options = new DbContextOptionsBuilder<RequestDbContext>().UseNpgsql(connection).Options;
        return new RequestDbContext(options);
    }
}
