public abstract class Producto
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public decimal PrecioBase { get; private set; }

    protected Producto() { } 

    protected Producto(string nombre, decimal precioBase)
    {
        Id = Guid.NewGuid();
        Nombre = string.IsNullOrWhiteSpace(nombre) ? throw new ArgumentException("Nombre inválido") : nombre;
        PrecioBase = precioBase < 0 ? throw new ArgumentException("Precio inválido") : precioBase;
    }

    public abstract decimal PrecioFinal();
}