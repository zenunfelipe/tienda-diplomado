using Microsoft.EntityFrameworkCore;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;
using Tienda.Infrastructure.Persistence;

namespace Tienda.Infrastructure.Repositories;

public sealed class PostgresProductoRepository : IProductoRepository
{
    private readonly TiendaDbContext _db;
    public PostgresProductoRepository(TiendaDbContext db) => _db = db;

    public async Task AgregarAsync(Producto p, CancellationToken ct = default)
    {
        _db.Productos.Add(p);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default)
        => await _db.Productos.AsNoTracking().ToListAsync(ct);

    public async Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task ActualizarAsync(Producto p, CancellationToken ct = default)
    {
        _db.Productos.Update(p);
        await _db.SaveChangesAsync(ct);
    }

    public async Task EliminarAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _db.Productos.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return;
        _db.Productos.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
