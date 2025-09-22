namespace Tienda.Application.Models;

public record CheckoutRequestDto(
    string ClienteDNI,
    string Nombre,
    string Direccion,
    string FormaPago,
    List<CheckoutItemDto> Items
);

public record CheckoutItemDto(
    Guid ProductoId,
    int Cantidad
);

public record CheckoutResponseDto(
    bool Exitoso,
    string Estado,
    Guid? PedidoId,
    string? MensajeError,
    List<string> Errores
);

public enum EstadoCheckout
{
    Iniciado,
    StockReservado,
    PedidoCreado,
    PedidoConfirmado,
    Completado,
    Fallido,
    Compensado
}