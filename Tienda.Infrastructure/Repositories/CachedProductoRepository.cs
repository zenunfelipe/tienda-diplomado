using System.Text.Json;
using StackExchange.Redis;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Repositories;

public sealed class CachedProductoRepository : IProductoRepository
{
    private readonly IProductoRepository _inner;
    private readonly IDatabase _cache;
    private static readonly string CacheKeyAll = "productos:all";
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(2);

    public CachedProductoRepository(IProductoRepository inner, IConnectionMultiplexer mux)
    {
        _inner = inner;
        _cache = mux.GetDatabase();
    }

    public async Task AgregarAsync(Producto p, CancellationToken ct = default)
    {
        await _inner.AgregarAsync(p, ct);
        await _cache.KeyDeleteAsync(CacheKeyAll); // invalidar lista
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default)
    {
        var cached = await _cache.StringGetAsync(CacheKeyAll);
        if (cached.HasValue)
        {
            var dtos = JsonSerializer.Deserialize<List<ProductoDto>>(cached!)!;
            return dtos.Select(FromDto).ToList();
        }

        var fresh = await _inner.ListarAsync(ct);
        var toCache = JsonSerializer.Serialize(fresh.Select(ToDto).ToList());
        await _cache.StringSetAsync(CacheKeyAll, toCache, Ttl);
        return fresh;
    }

    public async Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        // Intento con lista en caché
        var cached = await _cache.StringGetAsync(CacheKeyAll);
        if (cached.HasValue)
        {
            var dtos = JsonSerializer.Deserialize<List<ProductoDto>>(cached!)!;
            var dto = dtos.FirstOrDefault(x => x.Id == id);
            if (dto is not null) return FromDto(dto);
        }

        // Fallback al repositorio real
        return await _inner.ObtenerPorIdAsync(id, ct);
    }

    public async Task ActualizarAsync(Producto p, CancellationToken ct = default)
    {
        await _inner.ActualizarAsync(p, ct);
        await _cache.KeyDeleteAsync(CacheKeyAll); // invalidar lista
    }

    public async Task EliminarAsync(Guid id, CancellationToken ct = default)
    {
        await _inner.EliminarAsync(id, ct);
        await _cache.KeyDeleteAsync(CacheKeyAll); // invalidar lista
    }

    // ---- DTOs para serializar en caché ----
    private record ProductoDto(Guid Id, string Nombre, decimal PrecioBase, string Tipo, string? Autor, int? GarantiaMeses);

    private static ProductoDto ToDto(Producto p) => p switch
    {
        Libro l       => new(l.Id, l.Nombre, l.PrecioBase, "libro", l.Autor, null),
        Electronico e => new(e.Id, e.Nombre, e.PrecioBase, "electronico", null, e.GarantiaMeses),
        _ => throw new NotSupportedException()
    };

    private static Producto FromDto(ProductoDto d) => d.Tipo switch
    {
        // Importante: tus entidades generan Id en el ctor; si necesitas preservar el Id exacto,
        // considera exponer un método de fábrica o constructor interno que acepte Id para reconstruir.
        "libro"       => new Libro(d.Nombre, d.PrecioBase, d.Autor!),
        "electronico" => new Electronico(d.Nombre, d.PrecioBase, d.GarantiaMeses ?? 0),
        _ => throw new NotSupportedException()
    };
}
