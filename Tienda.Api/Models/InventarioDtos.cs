using System.ComponentModel.DataAnnotations;

namespace Tienda.Api.Models;

public record InventarioResponseDto(
    Guid Id,
    Guid ProductoId,
    int Cantidad
);

// POST/PUT
public class InventarioUpsertDto
{
    [Required] public Guid ProductoId { get; set; } = default!;
    [Range(0, int.MaxValue)] public int Cantidad { get; set; } // Stock
}

// PATCH (parcial): todas opcionales
public class InventarioPatchDto
{
    [Range(0, int.MaxValue)] public int? Cantidad { get; set; } // Stock
}