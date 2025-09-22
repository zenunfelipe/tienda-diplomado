using System.ComponentModel.DataAnnotations;

namespace Tienda.Application.Models;

public record AjustarStockRequest(
    Guid ProductoId, 
    int Cantidad
);

public record ReservarStockRequest(
    List<ItemStock> Items
);

public record ItemStock(
    Guid ProductoId, 
    int Cantidad
);