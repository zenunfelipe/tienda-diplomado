using Tienda.Domain.Entities;

namespace Tienda.Application.Contracts;

public interface IProductoRepository
{
    Task AgregarAsync(Producto p, CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default);

    Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);
    Task ActualizarAsync(Producto p, CancellationToken ct = default);
    Task EliminarAsync(Guid id, CancellationToken ct = default);
}