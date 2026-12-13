FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/PurchaseRequests.Api/PurchaseRequests.Api.csproj backend/PurchaseRequests.Api/
RUN dotnet restore backend/PurchaseRequests.Api/PurchaseRequests.Api.csproj

COPY backend/PurchaseRequests.Api/ backend/PurchaseRequests.Api/
COPY xml-samples/quotation.xsd xml-samples/quotation.xsd

RUN dotnet publish backend/PurchaseRequests.Api/PurchaseRequests.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet PurchaseRequests.Api.dll"]
