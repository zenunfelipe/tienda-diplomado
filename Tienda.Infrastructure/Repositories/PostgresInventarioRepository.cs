using Microsoft.EntityFrameworkCore;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;
using Tienda.Infrastructure.Persistence;
using Tienda.Application.Models;

namespace Tienda.Infrastructure.Repositories;

public sealed class PostgresInventarioRepository : IInventarioRepository
{
    private readonly TiendaDbContext _db;
    public PostgresInventarioRepository(TiendaDbContext db) => _db = db;

    public async Task AgregarAsync(Inventario inventario, CancellationToken ct = default)
    {
        await _db.Inventarios.AddAsync(inventario, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Inventario>> ListarAsync(CancellationToken ct = default)
        => await _db.Inventarios.AsNoTracking().ToListAsync(ct);

    public async Task<Inventario?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Inventarios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<ProductoInventarioResponseDto?> ObtenerProductoConInventarioAsync(Guid productoId, CancellationToken ct = default)
    {
        var resultado = await (from p in _db.Productos
                            join i in _db.Inventarios on p.Id equals i.ProductoId
                            where p.Id == productoId
                            select new
                            {
                                ProductoId = p.Id,
                                Nombre = p.Nombre,
                                PrecioBase = p.PrecioBase,
                                Producto = p,
                                Cantidad = i.Stock
                            }).AsNoTracking().FirstOrDefaultAsync(ct);

        if (resultado == null)
            return null;
            
        var tipo = resultado.Producto switch
        {
            Libro => "libro",
            Electronico => "electronico",
            _ => "desconocido"
        };

        var autor = resultado.Producto is Libro libro ? libro.Autor : null;
        var garantiaMeses = resultado.Producto is Electronico electronico ? electronico.GarantiaMeses : (int?)null;

        return new ProductoInventarioResponseDto(
            resultado.ProductoId,
            tipo,
            resultado.Nombre,
            resultado.PrecioBase,
            autor,
            garantiaMeses,
            resultado.Cantidad
        );
    }

    public async Task<IReadOnlyList<ProductoInventarioResponseDto>> ObtenerTodoElStockAsync(CancellationToken ct = default)
    {
        var resultados = await (from p in _db.Productos
                            join i in _db.Inventarios on p.Id equals i.ProductoId
                            select new
                            {
                                ProductoId = p.Id,
                                Nombre = p.Nombre,
                                PrecioBase = p.PrecioBase,
                                Producto = p,
                                Cantidad = i.Stock
                            }).AsNoTracking().ToListAsync(ct);

        return resultados.Select(resultado => 
        {
            var tipo = resultado.Producto switch
            {
                Libro => "libro",
                Electronico => "electronico",
                _ => "desconocido"
            };

            var autor = resultado.Producto is Libro libro ? libro.Autor : null;
            var garantiaMeses = resultado.Producto is Electronico electronico ? electronico.GarantiaMeses : (int?)null;

            return new ProductoInventarioResponseDto(
                resultado.ProductoId,
                tipo,
                resultado.Nombre,
                resultado.PrecioBase,
                autor,
                garantiaMeses,
                resultado.Cantidad
            );
        }).ToList();
    }

public async Task<bool> AjustarStockAsync(Guid productoId, int cantidad, CancellationToken ct = default)
{
    var inventario = await _db.Inventarios
        .FirstOrDefaultAsync(i => i.ProductoId == productoId, ct);
    
    try
    {
        if (inventario == null)
        {
            var productoExiste = await _db.Productos.AnyAsync(p => p.Id == productoId, ct);
            if (!productoExiste)
                return false;
            
            var stockInicial = cantidad >= 0 ? cantidad : 0;
            inventario = new Inventario(productoId, stockInicial);
            await _db.Inventarios.AddAsync(inventario, ct);
        }
        else
        {
            inventario.AjustarStock(cantidad);
        }
        
        await _db.SaveChangesAsync(ct);
        return true;
    }
    catch (InvalidOperationException)
    {
        return false;
    }
    catch (ArgumentException)
    {
        return false;
    }
}

    public async Task<bool> ReservarStockAsync(List<(Guid ProductoId, int Cantidad)> items, CancellationToken ct = default)
    {
        using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            foreach (var (productoId, cantidad) in items)
            {
                var inventario = await _db.Inventarios.FirstOrDefaultAsync(i => i.ProductoId == productoId, ct);
                if (inventario == null || inventario.Stock < cantidad)
                {
                    await transaction.RollbackAsync(ct);
                    return false;
                }

                inventario.ReservarStock(cantidad);
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            return false;
        }
    }

    public async Task<bool> LiberarStockAsync(List<(Guid ProductoId, int Cantidad)> items, CancellationToken ct = default)
    {
        try
        {
            foreach (var (productoId, cantidad) in items)
            {
                var inventario = await _db.Inventarios.FirstOrDefaultAsync(i => i.ProductoId == productoId, ct);
                if(inventario != null)
                {
                    inventario.LiberarStock(cantidad);
                }
            }

            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }
}