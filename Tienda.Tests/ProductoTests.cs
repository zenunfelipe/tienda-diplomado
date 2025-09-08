using Tienda.Domain.Entities;

namespace Tienda.Tests;

public class ProductoTests
{
    [Fact]
    public void Libro_PrecioFinal_AplicaDescuentoDelCincoPorCiento()
    {
        var libro = new Libro("DDD Hecho Fácil", 120_000m, "Juan Pérez");
        var precio = libro.PrecioFinal();
        precio.Should().Be(114_000m);
    }

    [Fact]
    public void Electronico_PrecioFinal_AplicaIVA19()
    {
        var e = new Electronico("Teclado", 200_000m, 24);
        var precio = e.PrecioFinal();
        precio.Should().Be(238_000m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Producto_Constructor_NombreInvalido_LanzaExcepcion(string? nombre)
    {
        Action act1 = () => new Libro(nombre!, 10_000m, "Autor");
        Action act2 = () => new Electronico(nombre!, 10_000m, 12);
        act1.Should().Throw<ArgumentException>();
        act2.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Producto_Constructor_PrecioNegativo_LanzaExcepcion(decimal precioBase)
    {
        Action act1 = () => new Libro("Algo", precioBase, "Autor");
        Action act2 = () => new Electronico("Algo", precioBase, 12);
        act1.Should().Throw<ArgumentException>();
        act2.Should().Throw<ArgumentException>();
    }
}