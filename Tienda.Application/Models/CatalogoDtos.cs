using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record CatalogoResponseDto(
    Guid Id,
    string Nombre, 
    string Tipo,
    decimal PrecioBase,
    string? Autor,
    int? GarantiaMeses,
    int StockDisponible,
    bool EnStock
);