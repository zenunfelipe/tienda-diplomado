using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tienda.Infrastructure.Persistence;

public sealed class TiendaDbContextFactory : IDesignTimeDbContextFactory<TiendaDbContext>
{
    public TiendaDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TiendaDbContext>();


        var cs = Environment.GetEnvironmentVariable("TIENDA_CS");

   
        cs ??= "Host=localhost;Port=5432;Database=tienda;Username=postgres;Password=postgres";

        options.UseNpgsql(cs);
        return new TiendaDbContext(options.Options);
    }
}