using Tienda.Domain.Entities;
using Tienda.Application.Models;

namespace Tienda.Application.Contracts;

public interface IInventarioRepository
{
    Task AgregarAsync(Inventario i, CancellationToken ct = default);
    Task<IReadOnlyList<Inventario>> ListarAsync(CancellationToken ct = default);

    Task<Inventario?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);
    Task<ProductoInventarioResponseDto?> ObtenerProductoConInventarioAsync(Guid productoId, CancellationToken ct = default);

    Task<IReadOnlyList<ProductoInventarioResponseDto>> ObtenerTodoElStockAsync(CancellationToken ct = default);
    Task<bool> AjustarStockAsync(Guid productoId, int cantidad, CancellationToken ct = default);
    Task<bool> ReservarStockAsync(List<(Guid ProductoId, int Cantidad)> items, CancellationToken ct = default);
    Task<bool> LiberarStockAsync(List<(Guid ProductoId, int Cantidad)> items, CancellationToken ct = default);
}