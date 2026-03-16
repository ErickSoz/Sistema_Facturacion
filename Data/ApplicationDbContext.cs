using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Domain DbSets (Punto 4)
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Marca> Marcas { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Factura> Facturas { get; set; }
        public DbSet<FacturaDetalle> FacturaDetalles { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<Compra> Compras { get; set; }
        public DbSet<CompraDetalle> CompraDetalles { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Decimal precision
            builder.Entity<Producto>()
                .Property(p => p.PrecioCompra)
                .HasPrecision(18, 2);
            builder.Entity<Producto>()
                .Property(p => p.PrecioVenta)
                .HasPrecision(18, 2);
            builder.Entity<FacturaDetalle>()
                .Property(d => d.PrecioUnitario)
                .HasPrecision(18, 2);
            builder.Entity<Factura>()
                .Property(f => f.Subtotal)
                .HasPrecision(18, 2);
            builder.Entity<Factura>()
                .Property(f => f.Impuesto)
                .HasPrecision(18, 2);
            builder.Entity<Factura>()
                .Property(f => f.Descuento)
                .HasPrecision(18, 2);
            builder.Entity<Factura>()
                .Property(f => f.Total)
                .HasPrecision(18, 2);
            builder.Entity<CompraDetalle>()
                .Property(d => d.PrecioUnitario)
                .HasPrecision(18, 2);
            builder.Entity<Compra>()
                .Property(c => c.Total)
                .HasPrecision(18, 2);

            // Unique index for product code
            builder.Entity<Producto>()
                .HasIndex(p => p.Codigo)
                .IsUnique();

            // Unique index for invoice code (nullable allowed)
            builder.Entity<Factura>()
                .HasIndex(f => f.Codigo)
                .IsUnique();

            // Relationships
            builder.Entity<Producto>()
                .HasOne(p => p.Categoria)
                .WithMany()
                .HasForeignKey(p => p.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Producto>()
                .HasOne(p => p.Marca)
                .WithMany()
                .HasForeignKey(p => p.MarcaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<FacturaDetalle>()
                .HasOne(d => d.Factura)
                .WithMany(f => f.Detalles)
                .HasForeignKey(d => d.FacturaId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FacturaDetalle>()
                .HasOne(d => d.Producto)
                .WithMany()
                .HasForeignKey(d => d.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Factura>()
                .HasOne(f => f.Cliente)
                .WithMany()
                .HasForeignKey(f => f.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MovimientoInventario>()
                .HasOne(m => m.Producto)
                .WithMany()
                .HasForeignKey(m => m.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CompraDetalle>()
                .HasOne(d => d.Compra)
                .WithMany(c => c.Detalles)
                .HasForeignKey(d => d.CompraId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CompraDetalle>()
                .HasOne(d => d.Producto)
                .WithMany()
                .HasForeignKey(d => d.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Compra>()
                .HasOne(c => c.Proveedor)
                .WithMany()
                .HasForeignKey(c => c.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
