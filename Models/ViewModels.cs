using System.ComponentModel.DataAnnotations;

namespace CajaActopan.Models;

public class LoginViewModel
{
    [Required] public string Username { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required] public int IDCaja { get; set; }
}

// Un ítem del carrito de cobro (se guarda en Session)
public class ItemCarrito
{
    public string ClaveN5 { get; set; } = "";
    public string Concepto { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public bool CobraIva { get; set; }
    public decimal ImporteIva { get; set; }
    public string ClaveSat { get; set; } = "";
    public string UnidadSat { get; set; } = "";
    public string Partida { get; set; } = "";
}

public class CajaIndexViewModel
{
    public string NombreCaja { get; set; } = "";
    public string Serie { get; set; } = "";
    public int ProximoFolio { get; set; }
    public List<Detalle> Conceptos { get; set; } = new();
    public List<ItemCarrito> Carrito { get; set; } = new();
    public decimal Subtotal => Carrito.Sum(x => x.PrecioUnitario * x.Cantidad);
    public decimal TotalIva => Carrito.Sum(x => x.ImporteIva);
    public decimal Total => Subtotal + TotalIva;
    // Para cargar orden de ingreso
    public string? SerieOrden { get; set; }
    public int FolioOrden { get; set; }
    public bool VieneDeCotizacion { get; set; }
    public int IdCotizacion { get; set; }
    public int IdDepartamento { get; set; }

    public string Nombre { get; set;  }
}

public class AgregarConceptoRequest
{
    public int ClaveN5 { get; set; }
    public int Cantidad { get; set; } = 1;
    public decimal? MontoOverride { get; set; }
}

public class GuardarReciboRequest
{
    public string Nombre { get; set; } = "";
    public string? SerieOrden { get; set; }
    public int FolioOrden { get; set; }
    public bool VieneDeCotizacion { get; set; }
    public int IdCotizacion { get; set; }
    public int IdDepartamento { get; set; }
}

public class OrdenesIndexViewModel
{
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;
    public string? FiltroSerie { get; set; }
    public int? FiltroFolio { get; set; }
    public bool UsarFiltroFolio { get; set; }
    public List<OrdenResumen> Ordenes { get; set; } = new();
}

public class OrdenResumen
{
    public DateTime Fecha { get; set; }
    public string? Serie { get; set; }
    public int Folio { get; set; }
    public string? Nombre { get; set; }
    public string? Departamento { get; set; }
    public decimal Total { get; set; }
    public string? Estado { get; set; }
    public int IdCotizacion { get; set; }
}

public class RecibosIndexViewModel
{
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;
    public string? FiltroSerie { get; set; }
    public int? FiltroFolio { get; set; }
    public bool UsarFiltroFolio { get; set; }
    public string TextoCaja { get; set; } = "";
    public List<ReciboResumen> Recibos { get; set; } = new();
}

public class ReciboResumen
{
    public int IdReciboMaestro { get; set; }
    public DateTime? Fecha { get; set; }
    public string? Serie { get; set; }
    public int Folio { get; set; }
    public string? Nombre { get; set; }
    public string? Departamento { get; set; }
    public decimal Total { get; set; }
    public string? Cancelado { get; set; }
    public string? MotivoCancelacion { get; set; }
}

public class CorteViewModel
{
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;
    public string TipoCaja { get; set; } = "MICAJA";  // MICAJA | TODAS
    public List<CorteLinea> Lineas { get; set; } = new();
    public decimal TotalGeneral => Lineas.Sum(x => x.Total);
    public int TotalRecibos => Lineas.Sum(x => x.NumRecibos);
}

public class CorteLinea
{
    public string? Departamento { get; set; }
    public string? Caja { get; set; }
    public int NumRecibos { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Iva { get; set; }
    public decimal Total { get; set; }
}

public class FacturacionViewModel
{
    public string Serie { get; set; } = "";
    public int Folio { get; set; }
    public string SerieRecibo { get; set; } = "";
    public int FolioRecibo { get; set; }
    public string? Nombre { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }

    // Datos fiscales
    public string RFC { get; set; } = "";
    public string RazonSocialCliente { get; set; } = "";
    public string UsoCFDI { get; set; } = "G03";
    public string FormaPago { get; set; } = "01";
    public string MetodoPago { get; set; } = "PUE";
    public string RegimenFiscal { get; set; } = "603";
    public string CPReceptor { get; set; } = "";

    public List<UsoCFDI> ListaUsoCFDI { get; set; } = new();
    public List<FormaPago> ListaFormaPago { get; set; } = new();
    public List<MetodoPago> ListaMetodoPago { get; set; } = new();
    public List<RegimenFiscal> ListaRegimenFiscal { get; set; } = new();
}

public class CancelacionRequest
{
    public string Serie { get; set; } = "";
    public int Folio { get; set; }
    public string Tipo { get; set; } = "RECIBO"; // RECIBO | ORDEN
    public string Motivo { get; set; } = "";
    public bool CancelarOrden { get; set; }
}
