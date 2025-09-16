namespace Tienda.Bff.Api.Models;
public sealed record ProductVm(
    Guid Id,
    string Name,
    string Type,
    string TypeBadge,
    decimal BasePrice,
    decimal FinalPrice,
    string DisplayPrice,
    string Currency,
    string? Author,
    int? WarrantyMonths
);
