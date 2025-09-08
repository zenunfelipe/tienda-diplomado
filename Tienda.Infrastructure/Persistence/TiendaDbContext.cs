using Microsoft.EntityFrameworkCore;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Persistence;

public sealed class TiendaDbContext : DbContext
{
    public TiendaDbContext(DbContextOptions<TiendaDbContext> options) : base(options) { }

    public DbSet<Producto> Productos => Set<Producto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Producto>(b =>
        {
            b.ToTable("productos");
            b.HasKey(p => p.Id);
            b.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
            b.Property(p => p.PrecioBase).HasColumnType("numeric(18,2)");

            b.HasDiscriminator<string>("discriminator")
             .HasValue<Libro>("libro")
             .HasValue<Electronico>("electronico");
        });

        modelBuilder.Entity<Libro>(b =>
        {
            b.Property(l => l.Autor).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Electronico>(b =>
        {
            b.Property(e => e.GarantiaMeses);
        });
    }
}