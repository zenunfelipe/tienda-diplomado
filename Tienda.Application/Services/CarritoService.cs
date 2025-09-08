
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;


namespace Tienda.Application.Services;

public sealed class CarritoService
{
    private readonly IProductoRepository _repo;

    public CarritoService(IProductoRepository repo)
    {
        _repo = repo;
    }

    public async Task<decimal> CalcularTotalAsync(CancellationToken ct = default)
    {
        var productos = await _repo.ListarAsync(ct);
        return productos.Sum(p => p.PrecioFinal());
    }

    public async Task AgregarProductoAsync(Producto p, CancellationToken ct = default)
        => await _repo.AgregarAsync(p, ct);
}