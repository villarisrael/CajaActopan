using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CajaActopan.Models;

[Table("User")]
public class Usuario
{
    [Key] public int UserID { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string EmailID { get; set; } = "";
    public string? Estado { get; set; }
    public int IDDepartamento { get; set; }
}

[Table("Caja")]
public class Caja
{
    [Key] public int IdCaja { get; set; }
    public string Nombre { get; set; } = "";
    public bool? Remota { get; set; }
    public bool? Aperturada { get; set; }
    public string? Serie { get; set; }
    public int Folio { get; set; }
}

[Table("Departamentos")]
public class Departamento
{
    [Key] public int IDDepartamento { get; set; }
    public string Nombre { get; set; } = "";
}

[Table("Detalle")]
public class Detalle
{
    [Key] public int ClaveN5 { get; set; }
    public string Cuenta { get; set; } = "";
    public string Concepto { get; set; } = "";
    public decimal Monto { get; set; }
    public string? Partida { get; set; }
    public string? ConceptoPartida { get; set; }
    public string ClaveSat { get; set; } = "";
    public string UnidadSat { get; set; } = "";
    public bool Iva { get; set; }
    public int iddepartamento { get; set; }
}

[Table("EncCotizaciones")]
public class EncCotizacion
{
    [Key] public int? idcotizacion { get; set; }
    public string? Serie { get; set; }
    public int Folio { get; set; }
    public string? Nombre { get; set; }
    public decimal subtotal { get; set; }
    public decimal iva { get; set; }
    public decimal Total { get; set; }
    public string? Estado { get; set; }
    public int iddepartamto { get; set; }
    public DateTime Fecha { get; set; }
    public string? MotivoCancelacion { get; set; }
}

[Table("detCotizaciones")]
public class DetCotizacion
{
    [Key] public int iddetcotizacion { get; set; }
    public int idcotizacion { get; set; }
    public string? claveN5 { get; set; }
    public string? conceptopartida { get; set; }
    public string? detalleConcepto { get; set; }
    public decimal subtotal { get; set; }
    public bool civa { get; set; }
    public decimal importeciva { get; set; }
    public string? calvesat { get; set; }
    public string? unidadsat { get; set; }
    public int Cantidad { get; set; }
}

[Table("ReciboMaestro")]
public class ReciboMaestro
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdReciboMaestro { get; set; }

    [Column(TypeName = "date")]
    public DateTime? Fecha { get; set; }

    [Key, Column(Order = 0)]
    public string Serie { get; set; } = "";

    [Key, Column(Order = 1), DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Folio { get; set; }

    public string? Nombre { get; set; }
    public string? Direccion1 { get; set; }
    public string? Direccion2 { get; set; }
    public string? Ubicacion { get; set; }
    public decimal Subtotal { get; set; }
    public decimal IVA { get; set; }
    public decimal Total { get; set; }
    public string Cancelado { get; set; } = "A";
    public string Catastral { get; set; } = " ";
    public string? Caja { get; set; }
    public string? SerieFacturado { get; set; }
    public int Facturado { get; set; }
    public int IDDepartamento { get; set; }
    public string? SerieOrdIngreso { get; set; }
    public int FolioOrdIngreso { get; set; }
    public string? MotivoCancelacion { get; set; }
}

[Table("ReciboEsclavo")]
public class ReciboEsclavo
{
    public int clave { get; set; }
    public string? Concepto { get; set; }
    public decimal Importe { get; set; }
    public bool IVA { get; set; }
    public decimal ImporteIva { get; set; }
    public decimal Cantidad { get; set; }
    public int Recibo { get; set; }
    public string Serie { get; set; } = "";
    [Key] public int llave { get; set; }
    public int? IDCaja { get; set; }
    public string Catastral { get; set; } = " ";
    public decimal MontoSinDescuento { get; set; }
    public decimal PorDescuento { get; set; }
    public int IDDepartamento { get; set; }
}

[Table("VDetalle")]
public class VDetalle
{
    [Key, Column(Order = 0)] public int llave { get; set; }
    public string? Partida { get; set; }
    [Key, Column(Order = 1)] public string ClaveSat { get; set; } = "";
    [Key, Column(Order = 2)] public int Clave { get; set; }
    [Key, Column(Order = 3)] public string UnidadSat { get; set; } = "";
    [Key, Column(Order = 4)] public decimal Cantidad { get; set; }
    [Key, Column(Order = 5)] public string Concepto { get; set; } = "";
    [Key, Column(Order = 6)] public bool IVA { get; set; }
    [Key, Column(Order = 7)] public decimal ImporteIva { get; set; }
    [Key, Column(Order = 8)] public decimal Importe { get; set; }
    [Key, Column(Order = 9)] public decimal MontoSindescuento { get; set; }
    [Key, Column(Order = 10)] public decimal pordescuento { get; set; }
    [Key, Column(Order = 11)] public string serie { get; set; } = "";
    [Key, Column(Order = 12)] public int recibo { get; set; }
    public int? IDCaja { get; set; }
    [Key, Column(Order = 13)] public string catastral { get; set; } = "";
}

[Table("Empresa")]
public class Empresa
{
    [Key] public int IDEmpresa { get; set; }
    public string? RazonSocial { get; set; }
    public string? Calle { get; set; }
    public string? NoExt { get; set; }
    public string? Colonia { get; set; }
    public string? Municipio { get; set; }
    public string? CP { get; set; }
    public string? Telefono { get; set; }
    public string? RFC { get; set; }
    public string? Siglas { get; set; }
    public byte[]? Logo { get; set; }
}

public class Apertura
{
    [Key] public int IDApertura { get; set; }
    public DateTime? Fecha { get; set; }
    public TimeSpan? HoraApe { get; set; }
    public TimeSpan? HoraCier { get; set; }
    public int? IDCaja { get; set; }
    public int? IDUser { get; set; }
    public bool? cerrado { get; set; }
    public string? direcmac { get; set; }
}

[Table("CaducidadCotizacion")]
public class CaducidadCotizacion
{
    [Key] public int idDepartamento { get; set; }
    public int dias { get; set; }
}

[Table("c_UsoCFDI")]
public class UsoCFDI
{
    [Key] public string? Clave { get; set; }
    public string? Descripcion { get; set; }
}

[Table("c_FormaPago")]
public class FormaPago
{
    [Key] public string? Clave { get; set; }
    public string? Descripcion { get; set; }
}

[Table("c_MetodoPago")]
public class MetodoPago
{
    [Key] public string? Clave { get; set; }
    public string? Descripcion { get; set; }
}

[Table("c_RegimenFiscal")]
public class RegimenFiscal
{
    [Key] public string? Clave { get; set; }
    public string? Descripcion { get; set; }
}

[Table("FolioVentas")]
public class FolioVentas
{
    [Key] public int IDFolioVentas { get; set; }
    public string? Serie { get; set; }
    public int Numero { get; set; }
    public int IDCaja { get; set; }
}
