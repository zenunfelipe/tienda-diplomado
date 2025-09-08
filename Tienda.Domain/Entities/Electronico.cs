namespace Tienda.Domain.Entities;

public sealed class Electronico : Producto
{
    public int GarantiaMeses { get; }

    public Electronico(string nombre, decimal precioBase, int garantiaMeses)
        : base(nombre, precioBase)
    {
        GarantiaMeses = garantiaMeses;
    }

    public override decimal PrecioFinal() => PrecioBase * 1.19m; // IVA 19%
}