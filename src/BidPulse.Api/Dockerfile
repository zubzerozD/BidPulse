FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar solución y csproj primero para aprovechar caché de capas Docker
COPY BidPulse.sln ./
COPY src/BidPulse.Domain/BidPulse.Domain.csproj src/BidPulse.Domain/
COPY src/BidPulse.Application/BidPulse.Application.csproj src/BidPulse.Application/
COPY src/BidPulse.Infrastructure/BidPulse.Infrastructure.csproj src/BidPulse.Infrastructure/
COPY src/BidPulse.Api/BidPulse.Api.csproj src/BidPulse.Api/
RUN dotnet restore src/BidPulse.Api/BidPulse.Api.csproj

# Copiar código fuente y publicar
COPY src/ src/
RUN dotnet publish src/BidPulse.Api/BidPulse.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BidPulse.Api.dll"]
