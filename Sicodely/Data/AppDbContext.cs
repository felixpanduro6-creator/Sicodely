using Microsoft.EntityFrameworkCore;
using Sicodely.Models;

namespace Sicodely.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Mesa> Mesas { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<PedidoDetalle> PedidoDetalles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.ToTable("usuarios");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.NombreUsuario).HasColumnName("nombre_usuario");
                entity.Property(e => e.PasswordHash).HasColumnName("password_hash");
                entity.Property(e => e.Rol).HasColumnName("rol");
                entity.Property(e => e.Activo).HasColumnName("activo");
                entity.Property(e => e.NombreCompleto).HasColumnName("nombre_completo");
            });

            modelBuilder.Entity<Categoria>(entity =>
            {
                entity.ToTable("categorias");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
            });

            modelBuilder.Entity<Producto>(entity =>
            {
                entity.ToTable("productos");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.CategoriaId).HasColumnName("categoria_id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
                entity.Property(e => e.Precio).HasColumnName("precio");
                entity.Property(e => e.PrecioJarra).HasColumnName("precio_jarra");
                entity.Property(e => e.PrecioLeche).HasColumnName("precio_leche");
                entity.Property(e => e.PrecioJarraLeche).HasColumnName("precio_jarra_leche");
                entity.Property(e => e.Descripcion).HasColumnName("descripcion");
                entity.Property(e => e.Activo).HasColumnName("activo");
            });

            modelBuilder.Entity<Mesa>(entity =>
            {
                entity.ToTable("mesas");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.NumeroMesa).HasColumnName("numero_mesa");
                entity.Property(e => e.Estado).HasColumnName("estado");
            });

            modelBuilder.Entity<Pedido>(entity =>
            {
                entity.ToTable("pedidos");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.MesaId).HasColumnName("mesa_id");
                entity.Property(e => e.MeseroId).HasColumnName("mesero_id");
                entity.Property(e => e.Estado).HasColumnName("estado");
                entity.Property(e => e.MetodoPago).HasColumnName("metodo_pago");
                entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion");
                entity.Property(e => e.Total).HasColumnName("total");
                entity.Property(e => e.Observacion).HasColumnName("observacion");

                entity.HasMany(p => p.Detalles)
                      .WithOne(d => d.Pedido)
                      .HasForeignKey(d => d.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PedidoDetalle>(entity =>
            {
                entity.ToTable("pedido_detalles");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.PedidoId).HasColumnName("pedido_id");
                entity.Property(e => e.ProductoId).HasColumnName("producto_id");
                entity.Property(e => e.Cantidad).HasColumnName("cantidad");
                entity.Property(e => e.PrecioUnitario).HasColumnName("precio_unitario");
                entity.Property(e => e.Notas).HasColumnName("notas");

                entity.HasOne(d => d.Pedido)
                      .WithMany(p => p.Detalles)
                      .HasForeignKey(d => d.PedidoId);

                entity.HasOne(d => d.Producto)
                      .WithMany()
                      .HasForeignKey(d => d.ProductoId);
            });
        }
    }
}