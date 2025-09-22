using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record CrearPedidoRequestDto(
    string ClienteDNI,
    string Nombre,
    string Direccion,
    string FormaPago,
    List<CrearPedidoDetalleDto> Detalles
);

public record CrearPedidoDetalleDto(
    Guid ProductoId,
    int Cantidad
);