using Despacho.Negocio.Calificaciones;
using Despacho.Negocio.Chat;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Datos;

public class NegocioDbContext : DbContext
{
    public NegocioDbContext(DbContextOptions<NegocioDbContext> options) : base(options)
    {
    }

    public DbSet<Envio> Envios => Set<Envio>();
    public DbSet<MensajeChat> MensajesChat => Set<MensajeChat>();
    public DbSet<HistorialEstadoEnvio> HistorialEstados => Set<HistorialEstadoEnvio>();
    public DbSet<PagoEnvio> Pagos => Set<PagoEnvio>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MensajeChat>(entity =>
        {
            entity.ToTable("MensajesChat");

            entity.Property(m => m.Texto)
                .IsRequired()
                .HasMaxLength(ServicioChat.LargoMaximo);

            // El chat siempre se lee por envío y en orden de llegada.
            entity.HasIndex(m => new { m.EnvioId, m.Id });

            // Cada mensaje pertenece a un envío.
            entity.HasOne<Envio>()
                .WithMany()
                .HasForeignKey(m => m.EnvioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HistorialEstadoEnvio>(entity =>
        {
            entity.ToTable("HistorialEstadosEnvio");

            entity.Property(h => h.EstadoAnterior)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(h => h.EstadoNuevo)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne<Envio>()
                .WithMany(e => e.Historial)
                .HasForeignKey(h => h.EnvioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PagoEnvio>(entity =>
        {
            entity.ToTable("PagosEnvio");

            entity.Property(p => p.Metodo)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(p => p.Monto)
                .HasPrecision(10, 2);

            // Un envío se cobra una sola vez.
            entity.HasOne<Envio>()
                .WithOne(e => e.Pago)
                .HasForeignKey<PagoEnvio>(p => p.EnvioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Envio>(entity =>
        {
            entity.ToTable("Envios");

            entity.Property(e => e.Estado)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.Modalidad)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.Tamano)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.OrigenTipoLugar)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.OrigenReferencia)
                .HasMaxLength(200);

            entity.Property(e => e.OrigenEdificio)
                .HasMaxLength(100);

            entity.Property(e => e.OrigenPiso)
                .HasMaxLength(20);

            entity.Property(e => e.OrigenApartamento)
                .HasMaxLength(20);

            entity.Property(e => e.OrigenIndicaciones)
                .HasMaxLength(150);

            entity.Property(e => e.DestinoTipoLugar)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.MetodoPago)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.DestinoReferencia)
                .HasMaxLength(200);

            entity.Property(e => e.DestinoEdificio)
                .HasMaxLength(100);

            entity.Property(e => e.DestinoPiso)
                .HasMaxLength(20);

            entity.Property(e => e.DestinoApartamento)
                .HasMaxLength(20);

            entity.Property(e => e.DestinoIndicaciones)
                .HasMaxLength(150);

            entity.Property(e => e.ContactoNombre)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.ContactoTelefono)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(e => e.DescripcionPaquete)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Costo)
                .HasPrecision(10, 2);

            entity.Property(e => e.CodigoRecogida)
                .HasMaxLength(CodigosConfirmacion.Digitos);

            entity.Property(e => e.CodigoEntrega)
                .HasMaxLength(CodigosConfirmacion.Digitos);

            entity.Property(e => e.ComentarioCalificacion)
                .HasMaxLength(ServicioCalificaciones.LargoMaximoComentario);

            entity.Property(e => e.Estado).IsConcurrencyToken();
            entity.Property(e => e.IntentosRecogida).IsConcurrencyToken();
            entity.Property(e => e.IntentosEntrega).IsConcurrencyToken();
            entity.Property(e => e.Calificacion).IsConcurrencyToken();

            entity.HasIndex(e => e.ClienteId);

            entity.HasIndex(e => e.RepartidorId);

            entity.HasIndex(e => e.Estado);
        });
    }
}
