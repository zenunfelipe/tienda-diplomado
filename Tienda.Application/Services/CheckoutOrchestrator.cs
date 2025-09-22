using Microsoft.Extensions.Logging;
using Tienda.Application.Contracts;
using Tienda.Application.Models;

namespace Tienda.Application.Services;

public interface ICheckoutOrchestrator
{
    Task<CheckoutResponseDto> ProcesarCheckoutAsync(CheckoutRequestDto request, CancellationToken ct = default);
}

public class CheckoutOrchestrator : ICheckoutOrchestrator
{
    private readonly IInventarioRepository _inventarioRepo;
    private readonly IPedidoRepository _pedidoRepo;
    private readonly ILogger<CheckoutOrchestrator> _logger;
    
    public CheckoutOrchestrator(
        IInventarioRepository inventarioRepo, 
        IPedidoRepository pedidoRepo,
        ILogger<CheckoutOrchestrator> logger)
    {
        _inventarioRepo = inventarioRepo;
        _pedidoRepo = pedidoRepo;
        _logger = logger;
    }
    
    public async Task<CheckoutResponseDto> ProcesarCheckoutAsync(CheckoutRequestDto request, CancellationToken ct = default)
    {
        var checkoutId = Guid.NewGuid();
        var itemsReservados = new List<(Guid ProductoId, int Cantidad)>();
        Guid? pedidoId = null;
        var estado = EstadoCheckout.Iniciado;
        
        _logger.LogInformation("=== INICIO SAGA CHECKOUT === ID: {CheckoutId}, Cliente: {ClienteDNI}", 
            checkoutId, request.ClienteDNI);
        
        try
        {
            // === PASO 1: RESERVAR STOCK ===
            _logger.LogInformation("PASO 1 - Iniciando reserva de stock para checkout {CheckoutId}", checkoutId);
            
            itemsReservados = request.Items.Select(i => (i.ProductoId, i.Cantidad)).ToList();
            
            foreach (var item in itemsReservados)
            {
                _logger.LogDebug("Intentando reservar {Cantidad} unidades del producto {ProductoId}", 
                    item.Cantidad, item.ProductoId);
            }
            
            var stockReservado = await _inventarioRepo.ReservarStockAsync(itemsReservados, ct);
            
            if (!stockReservado)
            {
                estado = EstadoCheckout.Fallido;
                _logger.LogWarning("PASO 1 FALLIDO - Stock insuficiente para checkout {CheckoutId}", checkoutId);
                return new CheckoutResponseDto(false, estado.ToString(), null, "Stock insuficiente", 
                    new List<string> { "No hay suficiente stock para algunos productos" });
            }
            
            estado = EstadoCheckout.StockReservado;
            _logger.LogInformation("PASO 1 EXITOSO - Stock reservado correctamente para checkout {CheckoutId}", checkoutId);
            
            // === PASO 2: CREAR PEDIDO ===
            _logger.LogInformation("PASO 2 - Iniciando creación de pedido para checkout {CheckoutId}", checkoutId);
            
            var crearPedidoRequest = new CrearPedidoRequestDto(
                request.ClienteDNI,
                request.Nombre,
                request.Direccion,
                request.FormaPago,
                request.Items.Select(i => new CrearPedidoDetalleDto(i.ProductoId, i.Cantidad)).ToList()
            );
            
            var pedido = await _pedidoRepo.CrearAsync(crearPedidoRequest, ct);
            pedidoId = pedido.Id;
            estado = EstadoCheckout.PedidoCreado;
            
            _logger.LogInformation("PASO 2 EXITOSO - Pedido {PedidoId} creado para checkout {CheckoutId}", 
                pedidoId, checkoutId);
            
            // === PASO 3: CONFIRMAR PEDIDO ===
            _logger.LogInformation("PASO 3 - Confirmando pedido {PedidoId} para checkout {CheckoutId}", 
                pedidoId, checkoutId);
            
            // Simular lógica de confirmación (en un caso real sería más compleja)
            await Task.Delay(100, ct); // Simula procesamiento
            
            estado = EstadoCheckout.PedidoConfirmado;
            _logger.LogInformation("PASO 3 EXITOSO - Pedido {PedidoId} confirmado para checkout {CheckoutId}", 
                pedidoId, checkoutId);
            
            // === ÉXITO COMPLETO ===
            estado = EstadoCheckout.Completado;
            _logger.LogInformation("=== SAGA CHECKOUT COMPLETADA EXITOSAMENTE === ID: {CheckoutId}, PedidoId: {PedidoId}", 
                checkoutId, pedidoId);
            
            return new CheckoutResponseDto(true, estado.ToString(), pedidoId, null, new List<string>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ERROR CRÍTICO en checkout {CheckoutId} durante {Estado}", 
                checkoutId, estado);
            
            // === COMPENSACIONES ===
            await CompensarAsync(checkoutId, estado, itemsReservados, pedidoId, ct);
            
            return new CheckoutResponseDto(false, EstadoCheckout.Compensado.ToString(), null, 
                ex.Message, new List<string> { $"Error durante el checkout: {ex.Message}" });
        }
    }
    
    private async Task CompensarAsync(
        Guid checkoutId, 
        EstadoCheckout estadoFallo, 
        List<(Guid ProductoId, int Cantidad)> itemsReservados, 
        Guid? pedidoId, 
        CancellationToken ct)
    {
        _logger.LogWarning("=== INICIANDO COMPENSACIONES === CheckoutId: {CheckoutId}, Estado de fallo: {Estado}", 
            checkoutId, estadoFallo);
        
        try
        {
            switch (estadoFallo)
            {
                case EstadoCheckout.PedidoCreado:
                case EstadoCheckout.PedidoConfirmado:
                    _logger.LogInformation("COMPENSACIÓN - Cancelando pedido {PedidoId} para checkout {CheckoutId}", 
                        pedidoId, checkoutId);
                    
                    // TODO: Implementar cancelación de pedido
                    // await _pedidoRepo.CancelarAsync(pedidoId.Value, ct);
                    _logger.LogInformation("COMPENSACIÓN - Pedido {PedidoId} cancelado (simulado)", pedidoId);
                    
                    goto case EstadoCheckout.StockReservado;
                    
                case EstadoCheckout.StockReservado:
                    _logger.LogInformation("COMPENSACIÓN - Liberando stock reservado para checkout {CheckoutId}", 
                        checkoutId);
                    
                    foreach (var item in itemsReservados)
                    {
                        _logger.LogDebug("Liberando {Cantidad} unidades del producto {ProductoId}", 
                            item.Cantidad, item.ProductoId);
                    }
                    
                    var stockLiberado = await _inventarioRepo.LiberarStockAsync(itemsReservados, ct);
                    
                    if (stockLiberado)
                    {
                        _logger.LogInformation("COMPENSACIÓN EXITOSA - Stock liberado para checkout {CheckoutId}", 
                            checkoutId);
                    }
                    else
                    {
                        _logger.LogError("COMPENSACIÓN FALLIDA - No se pudo liberar stock para checkout {CheckoutId}", 
                            checkoutId);
                    }
                    break;
                    
                default:
                    _logger.LogInformation("No se requieren compensaciones para estado {Estado} en checkout {CheckoutId}", 
                        estadoFallo, checkoutId);
                    break;
            }
            
            _logger.LogInformation("=== COMPENSACIONES COMPLETADAS === CheckoutId: {CheckoutId}", checkoutId);
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "ERROR CRÍTICO DURANTE COMPENSACIÓN - Checkout: {CheckoutId}. " +
                "REQUIERE INTERVENCIÓN MANUAL", checkoutId);
        }
    }
}