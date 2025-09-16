using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Repositories;

public sealed class MongoProductoRepository : IProductoRepository
{
    private readonly IMongoCollection<ProductoDoc> _col;

    public MongoProductoRepository(IConfiguration config)
    {
        var cs = config["Persistence:Mongo:ConnectionString"]!;
        var db = config["Persistence:Mongo:Database"] ?? "demo";
        var coll = config["Persistence:Mongo:Collection"] ?? "productos";
        var client = new MongoClient(cs);
        _col = client.GetDatabase(db).GetCollection<ProductoDoc>(coll);
    }

    public async Task AgregarAsync(Producto p, CancellationToken ct = default)
    {
        var doc = ToDoc(p);
        await _col.ReplaceOneAsync(x => x.id == doc.id, doc, new ReplaceOptions { IsUpsert = true }, ct);
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default)
        => (await _col.FindAsync(Builders<ProductoDoc>.Filter.Empty, cancellationToken: ct))
            .ToList(ct).Select(FromDoc).ToList();

    public async Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        // Buscar por el campo real de Mongo: "_id"
        var filter = Builders<ProductoDoc>.Filter.Eq("_id", id.ToString());
        var doc = await _col.Find(filter).FirstOrDefaultAsync(ct);
        return doc is null ? null : FromDoc(doc);
    }

    public async Task ActualizarAsync(Producto p, CancellationToken ct = default)
    {
        var doc = ToDoc(p);
        await _col.ReplaceOneAsync(x => x.id == doc.id, doc, new ReplaceOptions { IsUpsert = false }, ct);
    }

    public Task EliminarAsync(Guid id, CancellationToken ct = default)
        => _col.DeleteOneAsync(x => x.id == id.ToString(), ct);

    private record ProductoDoc(string id, string tipo, string nombre, decimal precioBase, string? autor, int? garantiaMeses);
    private static ProductoDoc ToDoc(Producto p) => p switch
    {
        Libro l => new(l.Id.ToString(), "libro", l.Nombre, l.PrecioBase, l.Autor, null),
        Electronico e => new(e.Id.ToString(), "electronico", e.Nombre, e.PrecioBase, null, e.GarantiaMeses),
        _ => throw new NotSupportedException()
    };
    private static Producto FromDoc(ProductoDoc d) => d.tipo switch
    {
        "libro" => new Libro(d.nombre, d.precioBase, d.autor!) { /* Id no se reasigna */ },
        "electronico" => new Electronico(d.nombre, d.precioBase, d.garantiaMeses ?? 0),
        _ => throw new NotSupportedException()
    };
}
