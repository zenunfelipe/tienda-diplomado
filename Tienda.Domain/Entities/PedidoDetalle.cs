public class PedidoDetalle
{
    public Guid Id { get; private set; }
    public Guid PedidoId { get; private set; }
    public Guid ProductoId { get; private set; }
    public int Cantidad { get; private set; }
    public decimal Total { get; private set; }

    public Pedido Pedido { get; private set; } = null!;
    public Producto Producto { get; private set; } = null!;

    protected PedidoDetalle() { }

    public PedidoDetalle(Guid pedidoId, Guid productoId, int cantidad)
    {
        Id = Guid.NewGuid();
        PedidoId = pedidoId;
        ProductoId = productoId;
        Cantidad = cantidad > 0 ? cantidad : throw new ArgumentException("Cantidad debe ser mayor a 0");
        Total = 0; 
    }

    public void CalcularTotal()
    {
        Total = Producto.PrecioBase * Cantidad;
    }
}