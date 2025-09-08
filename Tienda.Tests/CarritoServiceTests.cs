using Moq;
using Tienda.Application.Contracts;
using Tienda.Application.Services;
using Tienda.Domain.Entities;

namespace Tienda.Tests;

public class CarritoServiceTests
{
    [Fact]
    public async Task CalcularTotalAsync_SumaPrecioFinal_DeTodosLosProductos()
    {
        var productos = new List<Producto>
        {
            new Libro("DDD Hecho Fácil", 120_000m, "Juan Pérez"), // 114.000
            new Electronico("Teclado", 200_000m, 24)              // 238.000
        };

        var repo = new Mock<IProductoRepository>();
        repo.Setup(r => r.ListarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(productos);

        var service = new CarritoService(repo.Object);
        var total = await service.CalcularTotalAsync();

        total.Should().Be(352_000m);
        repo.Verify(r => r.ListarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AgregarProductoAsync_LlamaRepositorio_AgregarAsync()
    {
        var repo = new Mock<IProductoRepository>();
        var service = new CarritoService(repo.Object);
        var producto = new Libro("Clean Architecture", 100_000m, "Uncle Bob");

        await service.AgregarProductoAsync(producto);

        repo.Verify(r => r.AgregarAsync(producto, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CalcularTotalAsync_ConListaVacia_RetornaCero()
    {
        var repo = new Mock<IProductoRepository>();
        repo.Setup(r => r.ListarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Producto>());

        var service = new CarritoService(repo.Object);
        var total = await service.CalcularTotalAsync();

        total.Should().Be(0m);
    }
}