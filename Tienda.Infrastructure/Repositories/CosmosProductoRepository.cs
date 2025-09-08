using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Tienda.Application.Contracts;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Repositories;

public sealed class CosmosProductoRepository : IProductoRepository
{
    private readonly Container _container;

    public CosmosProductoRepository(IConfiguration config)
    {
        var cs = config["Persistence:Cosmos:ConnectionString"]!;
        var dbName = config["Persistence:Cosmos:Database"] ?? "tienda-db";
        var containerName = config["Persistence:Cosmos:Container"] ?? "productos";
        var client = new CosmosClient(cs, new CosmosClientOptions { ApplicationName = "Tienda" });
        _container = client.GetDatabase(dbName).GetContainer(containerName);
    }

    public Task AgregarAsync(Producto p, CancellationToken ct = default)
    {
        var doc = ToDoc(p);
        return _container.UpsertItemAsync(doc, new PartitionKey(doc.tipo), cancellationToken: ct);
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(CancellationToken ct = default)
    {
        var list = new List<ProductoDoc>();
        var it = _container.GetItemQueryIterator<ProductoDoc>("SELECT * FROM c");
        while (it.HasMoreResults)
            list.AddRange(await it.ReadNextAsync(ct));
        return list.Select(FromDoc).ToList();
    }

    public async Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        // Intentamos por ambas particiones posibles (libro/electronico) para demo
        foreach (var tipo in new[] { "libro", "electronico" })
        {
            try
            {
                var resp = await _container.ReadItemAsync<ProductoDoc>(id.ToString(), new PartitionKey(tipo), cancellationToken: ct);
                return FromDoc(resp.Resource);
            }
            catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { }
        }
        return null;
    }

    public Task ActualizarAsync(Producto p, CancellationToken ct = default)
    {
        var doc = ToDoc(p);
        return _container.UpsertItemAsync(doc, new PartitionKey(doc.tipo), cancellationToken: ct);
    }

    public Task EliminarAsync(Guid id, CancellationToken ct = default)
    {
        // Para demo, intentamos en ambas particiones
        return _container.DeleteItemAsync<ProductoDoc>(id.ToString(), new PartitionKey("libro"), cancellationToken: ct)
            .ContinueWith(async t =>
            {
                if (t.IsFaulted) // intenta electronico
                    await _container.DeleteItemAsync<ProductoDoc>(id.ToString(), new PartitionKey("electronico"), cancellationToken: ct);
            }).Unwrap();
    }

    private record ProductoDoc(string id, string tipo, string nombre, decimal precioBase, string? autor, int? garantiaMeses);
    private static ProductoDoc ToDoc(Producto p) => p switch
    {
        Libro l       => new(l.Id.ToString(), "libro",       l.Nombre, l.PrecioBase, l.Autor, null),
        Electronico e => new(e.Id.ToString(), "electronico", e.Nombre, e.PrecioBase, null, e.GarantiaMeses),
        _ => throw new NotSupportedException()
    };
    private static Producto FromDoc(ProductoDoc d) => d.tipo switch
    {
        "libro"       => new Libro(d.nombre, d.precioBase, d.autor!),
        "electronico" => new Electronico(d.nombre, d.precioBase, d.garantiaMeses ?? 0),
        _ => throw new NotSupportedException()
    };
}
