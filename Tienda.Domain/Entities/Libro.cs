namespace Tienda.Domain.Entities;

public sealed class Libro : Producto
{
    public string Autor { get; }

    public Libro(string nombre, decimal precioBase, string autor)
        : base(nombre, precioBase)
    {
        Autor = autor;
    }

    public override decimal PrecioFinal() => PrecioBase * 0.95m; // 5% descuento cultural
}