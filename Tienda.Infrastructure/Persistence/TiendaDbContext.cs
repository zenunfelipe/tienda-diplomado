using Microsoft.EntityFrameworkCore;
using Tienda.Domain.Entities;

namespace Tienda.Infrastructure.Persistence;

public sealed class TiendaDbContext : DbContext
{
    public TiendaDbContext(DbContextOptions<TiendaDbContext> options) : base(options) { }

    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Inventario> Inventarios => Set<Inventario>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<PedidoDetalle> PedidoDetalles => Set<PedidoDetalle>();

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

        modelBuilder.Entity<Inventario>(b =>
        {
            b.ToTable("inventarios");
            b.HasKey(i => i.Id);
            b.Property(i => i.ProductoId).IsRequired();
            b.Property(i => i.Stock).IsRequired();

            b.HasOne(i => i.Producto)
             .WithOne()
             .HasForeignKey<Inventario>(i => i.ProductoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Pedido>(b =>
        {
            b.ToTable("pedidos");
            b.HasKey(p => p.Id);
            b.Property(p => p.ClienteDNI).IsRequired();
            b.Property(p => p.Nombre).IsRequired();
            b.Property(p => p.Direccion).IsRequired();
            b.Property(p => p.FormaPago).IsRequired();
            b.Property(p => p.Total).HasColumnType("numeric(18,2)").IsRequired();
            b.Property(p => p.Estado).IsRequired();

            b.HasMany(p => p.PedidoDetalles)
             .WithOne(pd => pd.Pedido)
             .HasForeignKey(pd => pd.PedidoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PedidoDetalle>(b =>
        {
            b.ToTable("pedido_detalles");
            b.HasKey(pd => pd.Id);
            b.Property(pd => pd.PedidoId).IsRequired();
            b.Property(pd => pd.ProductoId).IsRequired();
            b.Property(pd => pd.Cantidad).IsRequired();
            b.Property(pd => pd.Total).HasColumnType("numeric(18,2)").IsRequired();

            b.HasOne(pd => pd.Producto)
             .WithMany()
             .HasForeignKey(pd => pd.ProductoId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}