
using Tienda.Bff.Api.Models;

namespace Tienda.Bff.Api.Mapping;

public static class ProductMapper
{
    private const decimal VAT = 0.19m;
    private const string CURRENCY = "COP";

    public static ProductVm ToVm(this ProductoDto p)
    {
        var final = decimal.Round(p.PrecioBase * (1 + VAT), 0, MidpointRounding.AwayFromZero);
        return new ProductVm(
            Id: p.Id,
            Name: p.Nombre,
            Type: p.Tipo.ToLowerInvariant(),
            TypeBadge: p.Tipo.ToLowerInvariant() switch
            {
                "libro" => "📚 Libro",
                "electronico" => "⚡ Electrónico",
                _ => "🛒 Producto"
            },
            BasePrice: p.PrecioBase,
            FinalPrice: final,
            DisplayPrice: $"{final:N0} {CURRENCY}",
            Currency: CURRENCY,
            Author: p.Autor,
            WarrantyMonths: p.GarantiaMeses
        );
    }
}
