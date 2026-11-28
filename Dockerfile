# ════════════════════════════════════════════════════════════
# Samaipata.API — Dockerfile Multi-stage Build
# ════════════════════════════════════════════════════════════
# Imagen base: mcr.microsoft.com/dotnet/sdk:8.0 (build)
# Imagen runtime: mcr.microsoft.com/dotnet/aspnet:8.0 (producción)
# Puerto expuesto: 8080 (estándar .NET 8 en contenedores)
# ════════════════════════════════════════════════════════════

# ── STAGE 1: Build ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar solo los .csproj para cachear restore
COPY Samaipata.API/Samaipata.API.csproj Samaipata.API/
COPY Samaipata.Application/Samaipata.Application.csproj Samaipata.Application/
COPY Samaipata.Core/Samaipata.Core.csproj Samaipata.Core/
COPY Samaipata.Infrastructure/Samaipata.Infrastructure.csproj Samaipata.Infrastructure/
RUN dotnet restore Samaipata.API/Samaipata.API.csproj

# Copiar todo el código fuente
COPY . .

# Build y publish en Release
WORKDIR /src/Samaipata.API
RUN dotnet publish -c Release -o /app/publish --no-restore

# ── STAGE 2: Runtime ────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copiar solo el output publicado (imagen mínima)
COPY --from=build /app/publish .

# Instalar curl para healthcheck
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Puerto para cloudflared tunnel (8080)
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
  CMD curl -f http://localhost:8080/api/health || exit 1

ENTRYPOINT ["dotnet", "Samaipata.API.dll"]
