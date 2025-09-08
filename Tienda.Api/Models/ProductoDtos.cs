using System.ComponentModel.DataAnnotations;

namespace Tienda.Api.Models;

public record ProductoResponseDto(
    Guid Id,
    string Tipo,
    string Nombre,
    decimal PrecioBase,
    string? Autor,
    int? GarantiaMeses,
    decimal PrecioFinal
);

// POST/PUT
public class ProductoUpsertDto
{
    [Required] public string Tipo { get; set; } = default!; // "libro" | "electronico"
    [Required, MinLength(1)] public string Nombre { get; set; } = default!;
    [Range(0, double.MaxValue)] public decimal PrecioBase { get; set; }

    // Campos específicos por tipo:
    public string? Autor { get; set; }          // libro
    public int? GarantiaMeses { get; set; }     // electronico
}

// PATCH (parcial): todas opcionales
public class ProductoPatchDto
{
    public string? Nombre { get; set; }
    public decimal? PrecioBase { get; set; }
    public string? Autor { get; set; }
    public int? GarantiaMeses { get; set; }
}
