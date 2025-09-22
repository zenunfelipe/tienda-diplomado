public class Inventario
{
    public Guid Id { get; private set; }
    public Guid ProductoId { get; private set; }
    public int Stock { get; private set; }

    public Producto Producto { get; private set; } = null!;

    protected Inventario() { }

    public Inventario(Guid productoId, int stock)
    {
        Id = Guid.NewGuid();
        ProductoId = productoId;
        Stock = stock < 0 ? throw new ArgumentException("Stock invalido") : stock;
    }

    public void ActualizarStock(int nuevoStock)
    {
        if (nuevoStock < 0) throw new ArgumentException("Stock inválido");
        Stock = nuevoStock;
    }

    public void AjustarStock(int cantidad)
    {
        var nuevoStock = Stock + cantidad;
        if (nuevoStock < 0)
            throw new InvalidOperationException("El stock no puede ser negativo");
        
        Stock = nuevoStock;
    }
    
    public bool TieneStockSuficiente(int cantidad)
    {
        return Stock >= cantidad;
    }
    
    public void ReservarStock(int cantidad)
    {
        if (!TieneStockSuficiente(cantidad))
            throw new InvalidOperationException($"Stock insuficiente. Disponible: {Stock}, Solicitado: {cantidad}");
        
        Stock -= cantidad;
    }
    
    public void LiberarStock(int cantidad)
    {
        Stock += cantidad;
    }
}