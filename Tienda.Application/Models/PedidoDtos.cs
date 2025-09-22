using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record PedidoResponseDto(
    Guid Id,
    string ClienteDNI,
    string Nombre,
    string Direccion,
    string FormaPago,
    decimal Total,
    string Estado,
    List<PedidoDetalleResponseDto> Detalles
);