using System.Collections.Concurrent;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Repositories;

public sealed class InMemoryProductoRepository : IProductoRepository
{
    // Diccionario thread-safe por Id
    private static readonly ConcurrentDictionary<Guid, Producto> _store = new();

    public Task AgregarAsync(Producto p, CancellationToken ct = default)
    {
        _store[p.Id] = p; // upsert in-memory
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default)
    {
        var list = _store.Values.ToList();
        return Task.FromResult<IReadOnlyList<Producto>>(list);
    }

    public Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryGetValue(id, out var p);
        return Task.FromResult(p);
    }

    public Task ActualizarAsync(Producto p, CancellationToken ct = default)
    {
        // Reemplaza por Id (si no existe, no falla; también podrías validar)
        _store[p.Id] = p;
        return Task.CompletedTask;
    }

    public Task EliminarAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
