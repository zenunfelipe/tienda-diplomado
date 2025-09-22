using System.Text.Json;
using StackExchange.Redis;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;
using Tienda.Application.Models;

namespace Tienda.Infrastructure.Repositories;

public sealed class CachedCatalogoRepository : ICatalogoRepository{
    private readonly IInventarioRepository _inventarioRepo;
    private readonly IDatabase _cache;
    private static readonly string CacheKeyAll = "catalogo:productos";
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(2);

    public CachedCatalogoRepository(IInventarioRepository inventarioRepo, IConnectionMultiplexer mux)
    {
        _inventarioRepo = inventarioRepo;
        _cache = mux.GetDatabase();
    }

    public async Task<IReadOnlyList<CatalogoResponseDto>> ObtenerCatalogoAsync(CancellationToken ct = default)
    {
        var cached = await _cache.StringGetAsync(CacheKeyAll);
        if (cached.HasValue)
        {
            return JsonSerializer.Deserialize<List<CatalogoResponseDto>>(cached!)!;
        }

        var productosConStock = await _inventarioRepo.ObtenerTodoElStockAsync(ct);
        
        var catalogo = productosConStock.Select(p => new CatalogoResponseDto(
            p.ProductoId,
            p.Nombre,
            p.Tipo,
            p.PrecioBase,
            p.Autor,
            p.GarantiaMeses,
            p.Cantidad,
            p.Cantidad > 0
        )).ToList();

        var toCache = JsonSerializer.Serialize(catalogo);
        await _cache.StringSetAsync(CacheKeyAll, toCache, Ttl);
        
        return catalogo;
    }

    public async Task InvalidarCacheAsync()
    {
        await _cache.KeyDeleteAsync(CacheKeyAll);
    } 
}