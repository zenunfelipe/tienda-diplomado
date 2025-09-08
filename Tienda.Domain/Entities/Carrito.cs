namespace Tienda.Domain.Entities;

public sealed class Carrito
{
    private readonly List<Producto> _items = new();
    public IReadOnlyCollection<Producto> Items => _items.AsReadOnly();

    public void Agregar(Producto p) => _items.Add(p);
    public void Quitar(Producto p) => _items.Remove(p);
}