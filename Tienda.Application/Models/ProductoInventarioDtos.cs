using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record ProductoInventarioResponseDto(
    Guid ProductoId,
    string Tipo,
    string Nombre,
    decimal PrecioBase,
    string? Autor,
    int? GarantiaMeses,
    int Cantidad
);