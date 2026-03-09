using CajaActopan.Models;
using Microsoft.EntityFrameworkCore;

namespace CajaActopan.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Caja> Cajas { get; set; }
    public DbSet<Departamento> Departamentos { get; set; }
    public DbSet<Detalle> Detalles { get; set; }
    public DbSet<EncCotizacion> EncCotizaciones { get; set; }
    public DbSet<DetCotizacion> DetCotizaciones { get; set; }
    public DbSet<ReciboMaestro> RecibosMaestro { get; set; }
    public DbSet<ReciboEsclavo> RecibosEsclavo { get; set; }
    public DbSet<VDetalle> VDetalles { get; set; }
    public DbSet<Empresa> Empresas { get; set; }
    public DbSet<Apertura> Aperturas { get; set; }
    public DbSet<CaducidadCotizacion> CaducidadCotizaciones { get; set; }
    public DbSet<UsoCFDI> UsosCFDI { get; set; }
    public DbSet<FormaPago> FormasPago { get; set; }
    public DbSet<MetodoPago> MetodosPago { get; set; }
    public DbSet<RegimenFiscal> RegimenesFiscales { get; set; }
    public DbSet<FolioVentas> FoliosVentas { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<ReciboMaestro>().HasKey(r => new { r.Serie, r.Folio });
        mb.Entity<VDetalle>().ToView("VDetalle").HasKey(v => new { v.llave, v.ClaveSat, v.Clave, v.UnidadSat, v.Cantidad, v.Concepto, v.IVA, v.ImporteIva, v.Importe, v.MontoSindescuento, v.pordescuento, v.serie, v.recibo, v.catastral });
        mb.Entity<Apertura>().ToTable("Aperturas");
        mb.Entity<Usuario>().ToTable("User");
        mb.Entity<EncCotizacion>().ToTable("EncCotizaciones");
    }
}
