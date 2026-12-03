using Microsoft.EntityFrameworkCore;
using Netix.Models;
namespace Netix.Data
{
    public class NetixDbContext : DbContext
    {
        public NetixDbContext(DbContextOptions<NetixDbContext> options) : base(options) { }
        public DbSet<Cliente> Clientes { get; set; } = null!;
        public DbSet<MikroTik> MikroTiks { get; set; } = null!;
        public DbSet<PlanInternet> PlanesInternet { get; set; } = null!;
        public DbSet<ConexionCliente> ConexionesClientes { get; set; } = null!;
        public DbSet<FacturacionCliente> FacturacionesClientes { get; set; } = null!;
        public DbSet<UsuarioSistema> UsuariosSistema { get; set; } = null!;
        public DbSet<Servicio> Servicios { get; set; } = null!;
        public DbSet<Empresa> Empresas { get; set; } = null!;
        public DbSet<Contrato> Contratos { get; set; } = null!;
        public DbSet<Factura> Facturas { get; set; } = null!;
        public DbSet<Pago> Pagos { get; set; } = null!;
        public DbSet<ConceptoFactura> ConceptosFactura { get; set; } = null!;
        public DbSet<SuspensionServicio> SuspensionesServicio { get; set; } = null!;
        public DbSet<ConfiguracionNotificacion> ConfiguracionesNotificacion { get; set; } = null!;
        public DbSet<SolicitudSoporte> SolicitudesSoporte { get; set; } = null!;
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<SolicitudSoporte>().HasOne<Cliente>().WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<SolicitudSoporte>().HasOne<Contrato>().WithMany().HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<SolicitudSoporte>().HasIndex(x => x.OperacionId).IsUnique();
            modelBuilder.Entity<ConfiguracionNotificacion>().HasIndex(x => x.Canal).IsUnique();
            modelBuilder.Entity<SuspensionServicio>().HasOne<Contrato>().WithMany()
                .HasForeignKey(x => x.ContratoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<SuspensionServicio>().HasIndex(x => x.ContratoId)
                .IsUnique().HasFilter("[FechaCancelacionUtc] IS NULL");
            modelBuilder.Entity<ConceptoFactura>().HasOne<Contrato>().WithMany()
                .HasForeignKey(x => x.ContratoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ConceptoFactura>().HasOne(x => x.Factura).WithMany()
                .HasForeignKey(x => x.FacturaId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ConceptoFactura>().HasIndex(x => x.OperacionId).IsUnique();
            modelBuilder.Entity<ConceptoFactura>().HasIndex(x => new { x.ContratoId, x.FacturaId });
            modelBuilder.Entity<ConceptoFactura>().ToTable(t => t.HasCheckConstraint(
                "CK_Conceptos_Importe", "([Tipo] = 'Descuento' AND [Importe] < 0) OR ([Tipo] IN ('Mensualidad','Instalacion','Reconexion','Servicio') AND [Importe] > 0)"));
            modelBuilder.Entity<Pago>().HasOne<Factura>().WithMany()
                .HasForeignKey(p => p.FacturaId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Pago>().HasIndex(p => p.OperacionId).IsUnique();
            modelBuilder.Entity<Pago>().ToTable(t => t.HasCheckConstraint(
                "CK_Pagos_Monto", "[Monto] > 0"));
            modelBuilder.Entity<Factura>().HasOne(f => f.Contrato).WithMany()
                .HasForeignKey(f => f.ContratoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Factura>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_Facturas_Importes", "[Subtotal] >= 0 AND [Itbis] >= 0 AND [Cdt] >= 0 AND [Isc] >= 0 AND [Total] >= 0 AND [SaldoPendiente] >= 0 AND [SaldoPendiente] <= [Total] AND [Total] = [Subtotal] + [Itbis] + [Cdt] + [Isc] + [AjusteRedondeo]");
                t.HasCheckConstraint("CK_Facturas_Fechas", "[FechaVencimiento] >= [FechaEmision] AND DAY([Periodo]) = 1");
            });
            modelBuilder.Entity<Contrato>().Ignore(c => c.NumeroContrato);
            modelBuilder.Entity<Contrato>().HasOne<Cliente>().WithMany().HasForeignKey(c => c.ClienteId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Contrato>().HasOne<PlanInternet>().WithMany().HasForeignKey(c => c.PlanInternetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Empresa>().Property(e => e.Id).ValueGeneratedNever();
            modelBuilder.Entity<Empresa>().ToTable(t => t.HasCheckConstraint("CK_Empresas_Unica", "[Id] = 1"));
            modelBuilder.Entity<ConexionCliente>().HasOne(c => c.Cliente).WithMany().HasForeignKey(c => c.ClienteId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ConexionCliente>().HasOne(c => c.MikroTik).WithMany().HasForeignKey(c => c.MikroTikId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ConexionCliente>().HasOne(c => c.PlanInternet).WithMany().HasForeignKey(c => c.PlanInternetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FacturacionCliente>().HasOne(f => f.Cliente).WithOne().HasForeignKey<FacturacionCliente>(f => f.ClienteId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FacturacionCliente>().HasIndex(f => f.ClienteId).IsUnique();
            modelBuilder.Entity<PlanInternet>().Property(p => p.Precio).HasPrecision(18, 2);
            modelBuilder.Entity<MikroTik>().Property(m => m.PorcentajeImpuesto).HasPrecision(5, 2);
            modelBuilder.Entity<UsuarioSistema>().HasIndex(u => u.NombreUsuario).IsUnique();
        }
    }
}
