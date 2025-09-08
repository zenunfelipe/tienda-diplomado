using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Tienda.Application.Contracts;
using Tienda.Application.Services;
using Tienda.Infrastructure.Persistence;
using Tienda.Infrastructure.Repositories;
using Tienda.Domain.Entities;
using MongoDB.Driver;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection()
    .AddLogging(b => b.AddConsole())
    .AddSingleton<CarritoService>()
    .AddSingleton<IConfiguration>(config);

var provider = config["Persistence:Provider"] ?? "postgres";
Console.WriteLine($"Provider: {provider}");


if (provider.Equals("postgres", StringComparison.OrdinalIgnoreCase))
{
    var cs = config["Persistence:Postgres:ConnectionString"];
    services.AddDbContext<TiendaDbContext>(opts => opts.UseNpgsql(cs));
    services.AddScoped<PostgresProductoRepository>();
}
else if (provider.Equals("cosmos", StringComparison.OrdinalIgnoreCase))
{
    services.AddScoped<CosmosProductoRepository>();

}
else if (provider.Equals("mongo", StringComparison.OrdinalIgnoreCase))
{
    
    services.AddScoped<MongoProductoRepository>();
}
else
{
    throw new NotSupportedException($"Provider '{provider}' no soportado.");
}

var cacheEnabled = bool.TryParse(config["Cache:Enabled"], out var ce) && ce;
if (cacheEnabled)
{
    services.AddSingleton<IConnectionMultiplexer>(
        _ => ConnectionMultiplexer.Connect(config["Cache:Redis"] ?? "localhost:6379"));
}


services.AddScoped<IProductoRepository>(sp =>
{
    if (provider.Equals("postgres", StringComparison.OrdinalIgnoreCase))
    {
        var inner = sp.GetRequiredService<PostgresProductoRepository>();
        if (cacheEnabled)
            return new CachedProductoRepository(inner, sp.GetRequiredService<IConnectionMultiplexer>());
        return inner;
    }

    else if (provider.Equals("mongo", StringComparison.OrdinalIgnoreCase))
    {
        var inner = sp.GetRequiredService<MongoProductoRepository>();
        return cacheEnabled
            ? new CachedProductoRepository(inner, sp.GetRequiredService<IConnectionMultiplexer>())
            : inner;
    }
    else 
    {
        var inner = sp.GetRequiredService<CosmosProductoRepository>();
        if (cacheEnabled)
            return new CachedProductoRepository(inner, sp.GetRequiredService<IConnectionMultiplexer>());
        return inner;
    }
});

var sp = services.BuildServiceProvider();
var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Tienda");

log.LogInformation("Iniciando demo con persistencia {provider}", provider);


var carrito = sp.GetRequiredService<CarritoService>();
await carrito.AgregarProductoAsync(new Libro("DDD Hecho Fácil", 120_000m, "Juan Pérez"));
await carrito.AgregarProductoAsync(new Electronico("Teclado Mecánico", 200_000m, 24));
var total = await carrito.CalcularTotalAsync();
Console.WriteLine($"Total a pagar: {total:C0}");
