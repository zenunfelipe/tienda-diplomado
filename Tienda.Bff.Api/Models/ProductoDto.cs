
namespace Tienda.Bff.Api.Models;

public sealed record ProductoDto(Guid Id, string Tipo, string Nombre, decimal PrecioBase,
                                 string? Autor = null, int? GarantiaMeses = null);
