using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Tienda.Infrastructure.Persistence.Mongo;

public sealed class ProductoDoc
{
    // Se guarda en Mongo en el campo _id (string con formato Guid)
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonElement("tipo")]
    public string Tipo { get; set; } = default!;

    [BsonElement("nombre")]
    public string Nombre { get; set; } = default!;

    [BsonElement("precioBase")]
    [BsonRepresentation(BsonType.Decimal128)]
    public decimal PrecioBase { get; set; }

    [BsonElement("autor")]
    public string? Autor { get; set; }

    [BsonElement("garantiaMeses")]
    public int? GarantiaMeses { get; set; }
}
