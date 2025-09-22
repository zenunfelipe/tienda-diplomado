using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record PedidoDetalleResponseDto(
    Guid Id,
    Guid ProductoId,
    string NombreProducto,
    int Cantidad,
    decimal PrecioBase,
    decimal Total
);