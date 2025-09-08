# ====== Build ======
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiamos TODO el repo (filtrado por .dockerignore)
COPY . .

# Restaura y publica usando la CARPETA del proyecto (no el archivo)
# Esto detecta automáticamente el .csproj dentro de Tienda.Api
RUN dotnet restore ./Tienda.Api
RUN dotnet publish ./Tienda.Api -c Release -o /app/publish /p:UseAppHost=false

# ====== Runtime ======
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# (Opcional) curl para healthcheck
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Usuario no-root
RUN useradd -m appuser
USER appuser

COPY --from=build /app/publish ./

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Tienda.Api.dll"]
