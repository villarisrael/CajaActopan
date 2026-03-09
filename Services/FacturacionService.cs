namespace CajaActopan.Services;

/// <summary>
/// Servicio de timbrado SAT vía MultiFacturasSDK.
/// Requiere MultiFacturasSDK.dll en carpeta Librerias/.
/// </summary>
public class FacturacionService
{
    private readonly IConfiguration _cfg;

    public FacturacionService(IConfiguration cfg) => _cfg = cfg;

    public class ResultadoTimbrado
    {
        public bool Exito { get; set; }
        public string? Mensaje { get; set; }
        public string? SerieFactura { get; set; }
        public int FolioFactura { get; set; }
        public string? UrlPdf { get; set; }
        public string? UrlXml { get; set; }
    }

    public ResultadoTimbrado Timbrar(
        string rfc, string razonSocial, string cpReceptor,
        string usoCfdi, string formaPago, string metodoPago,
        string regimenFiscalReceptor,
        string serieRecibo, int folioRecibo,
        decimal subtotal, decimal total,
        List<(string Concepto, decimal Precio, string ClaveSat, string UnidadSat, string Partida)> conceptos)
    {
#if MULTIFACTURAS_AVAILABLE
        try
        {
            var sdk = new MultiFacturasSDK.MFSDK();
            string usuario = _cfg["AppSettings:UsuarioMultifacturas"] ?? "";
            string pass    = _cfg["AppSettings:PasswordMultifacturas"] ?? "";
            bool prueba    = (_cfg["AppSettings:TimbrarPrueba"] ?? "SI") == "SI";

            // Aquí se construye el XML CFDI 4.0 y se timbra con el SDK.
            // Integración completa a implementar según documentación de MultiFacturas.
            throw new NotImplementedException("Implementar lógica CFDI 4.0 con MultiFacturasSDK");
        }
        catch (Exception ex)
        {
            return new ResultadoTimbrado { Exito = false, Mensaje = ex.Message };
        }
#else
        return new ResultadoTimbrado
        {
            Exito = false,
            Mensaje = "MultiFacturasSDK.dll no disponible. Copia la DLL a la carpeta Librerias/ y recompila."
        };
#endif
    }
}
