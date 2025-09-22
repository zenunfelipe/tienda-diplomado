# ====== Build ======
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore ./Tienda.Api
RUN dotnet publish ./Tienda.Api -c Release -o /app/publish /p:UseAppHost=false

# ====== Runtime ======
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

RUN useradd -m appuser

COPY --from=build /app/publish ./

# Copiar script de entrada
COPY entrypoint.sh ./
RUN chmod +x entrypoint.sh && chown appuser:appuser entrypoint.sh

USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["./entrypoint.sh"]