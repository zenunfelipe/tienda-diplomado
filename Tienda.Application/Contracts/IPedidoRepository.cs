using Tienda.Application.Models;
using Tienda.Domain.Entities;

namespace Tienda.Application.Contracts;

public interface IPedidoRepository
{
    Task<Pedido> CrearAsync(CrearPedidoRequestDto request, CancellationToken ct = default);
    Task<PedidoResponseDto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PedidoResponseDto>> ListarAsync(CancellationToken ct = default);
}