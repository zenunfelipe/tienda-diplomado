using Tienda.Api.Models;
using Tienda.Domain.Entities;

namespace Tienda.Api.Models;

public static class Mappers
{
    public static ProductoResponseDto ToDto(this Producto p) => p switch
    {
        Libro l       => new ProductoResponseDto(l.Id, "libro", l.Nombre, l.PrecioBase, l.Autor, null, l.PrecioFinal()),
        Electronico e => new ProductoResponseDto(e.Id, "electronico", e.Nombre, e.PrecioBase, null, e.GarantiaMeses, e.PrecioFinal()),
        _ => throw new NotSupportedException()
    };

    public static Producto ToEntity(this ProductoUpsertDto dto)
        => dto.Tipo.ToLowerInvariant() switch
        {
            "libro"       => new Libro(dto.Nombre, dto.PrecioBase, dto.Autor ?? throw new ArgumentException("Autor requerido para libro")),
            "electronico" => new Electronico(dto.Nombre, dto.PrecioBase, dto.GarantiaMeses ?? 0),
            _ => throw new ArgumentException("Tipo inválido (libro|electronico)")
        };

    // Aplica patch sobre una entidad existente (validaciones simples)
    public static void ApplyPatch(this Producto p, ProductoPatchDto patch)
    {
        if (patch.Nombre is not null && !string.IsNullOrWhiteSpace(patch.Nombre))
        {
            var campo = typeof(Producto).GetProperty(nameof(Producto.Nombre));
            campo!.SetValue(p, patch.Nombre);
        }
        if (patch.PrecioBase.HasValue)
        {
            if (patch.PrecioBase.Value < 0) throw new ArgumentException("PrecioBase inválido");
            var campo = typeof(Producto).GetProperty(nameof(Producto.PrecioBase));
            campo!.SetValue(p, patch.PrecioBase.Value);
        }

        switch (p)
        {
            case Libro l when patch.Autor is not null:
                typeof(Libro).GetProperty(nameof(Libro.Autor))!.SetValue(l, patch.Autor);
                break;
            case Electronico e when patch.GarantiaMeses.HasValue:
                typeof(Electronico).GetProperty(nameof(Electronico.GarantiaMeses))!.SetValue(e, patch.GarantiaMeses.Value);
                break;
        }
    }

    public static InventarioResponseDto ToDto(this Inventario i)
        => new(i.Id, i.ProductoId, i.Stock);

    public static Inventario ToEntity(this InventarioUpsertDto dto)
        => new(dto.ProductoId, dto.Cantidad);

    public static void ApplyPatch(this Inventario i, InventarioPatchDto patch)
    {
        if (patch.Cantidad.HasValue)
        {
            i.ActualizarStock(patch.Cantidad.Value);
        }
    }
}
