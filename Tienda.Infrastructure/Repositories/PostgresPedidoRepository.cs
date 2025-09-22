using Microsoft.EntityFrameworkCore;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;
using Tienda.Infrastructure.Persistence;
using Tienda.Application.Models;

namespace Tienda.Infrastructure.Repositories;

public sealed class PostgresPedidoRepository : IPedidoRepository
{
    private readonly TiendaDbContext _db;
    
    public PostgresPedidoRepository(TiendaDbContext db) => _db = db;

    public async Task<Pedido> CrearAsync(CrearPedidoRequestDto request, CancellationToken ct = default)
    {

        var pedido = new Pedido(
            request.ClienteDNI,
            request.Nombre,
            request.Direccion,
            request.FormaPago,
            0,
            "Pendiente"
        );

        foreach (var detalle in request.Detalles)
        {
            var producto = await _db.Productos.FindAsync(detalle.ProductoId, ct);
            if (producto == null)
                throw new ArgumentException($"Producto {detalle.ProductoId} no encontrado");

            var pedidoDetalle = new PedidoDetalle(pedido.Id, detalle.ProductoId, detalle.Cantidad);
            
            typeof(PedidoDetalle).GetProperty("Producto")!
                .SetValue(pedidoDetalle, producto);
            
            pedidoDetalle.CalcularTotal();
            
            pedido.PedidoDetalles.Add(pedidoDetalle);
        }

        pedido.CalcularTotal();

        await _db.Pedidos.AddAsync(pedido, ct);
        await _db.SaveChangesAsync(ct);

        return pedido;
    }

    public async Task<PedidoResponseDto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        var pedido = await _db.Pedidos
            .Include(p => p.PedidoDetalles)
                .ThenInclude(pd => pd.Producto)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (pedido == null)
            return null;

        return new PedidoResponseDto(
            pedido.Id,
            pedido.ClienteDNI,
            pedido.Nombre,
            pedido.Direccion,
            pedido.FormaPago,
            pedido.Total,
            pedido.Estado,
            pedido.PedidoDetalles.Select(pd => new PedidoDetalleResponseDto(
                pd.Id,
                pd.ProductoId,
                pd.Producto.Nombre,
                pd.Cantidad,
                pd.Producto.PrecioBase,
                pd.Total
            )).ToList()
        );
    }

    public async Task<IReadOnlyList<PedidoResponseDto>> ListarAsync(CancellationToken ct = default)
    {
        var pedidos = await _db.Pedidos
            .Include(p => p.PedidoDetalles)
                .ThenInclude(pd => pd.Producto)
            .AsNoTracking()
            .ToListAsync(ct);

        return pedidos.Select(pedido => new PedidoResponseDto(
            pedido.Id,
            pedido.ClienteDNI,
            pedido.Nombre,
            pedido.Direccion,
            pedido.FormaPago,
            pedido.Total,
            pedido.Estado,
            pedido.PedidoDetalles.Select(pd => new PedidoDetalleResponseDto(
                pd.Id,
                pd.ProductoId,
                pd.Producto.Nombre,
                pd.Cantidad,
                pd.Producto.PrecioBase,
                pd.Total
            )).ToList()
        )).ToList();
    }


}