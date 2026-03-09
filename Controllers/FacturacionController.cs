using CajaActopan.Data;
using CajaActopan.Models;
using CajaActopan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CajaActopan.Controllers;

[Authorize]
public class FacturacionController : Controller
{
    private readonly AppDbContext _db;
    private readonly FacturacionService _fac;
    private readonly IConfiguration _cfg;

    public FacturacionController(AppDbContext db, FacturacionService fac, IConfiguration cfg)
    { _db = db; _fac = fac; _cfg = cfg; }

    private int IDCaja => int.Parse(User.FindFirst("IDCaja")!.Value);

    // GET /Facturacion?serie=X&folio=N
    public async Task<IActionResult> Index(string serie, int folio)
    {
        var recibo = await _db.RecibosMaestro.FirstOrDefaultAsync(r => r.Serie == serie && r.Folio == folio);
        if (recibo == null) return NotFound();

        var serieFactura = await _db.FoliosVentas
            .Where(f => f.IDCaja == IDCaja).Select(f => f.Serie).LastOrDefaultAsync() ?? "";

        var vm = new FacturacionViewModel
        {
            SerieRecibo       = serie,
            FolioRecibo       = folio,
            Serie             = serieFactura,
            Nombre            = recibo.Nombre,
            Subtotal          = recibo.Subtotal,
            Total             = recibo.Total,
            ListaUsoCFDI      = await _db.UsosCFDI.OrderBy(x => x.Descripcion).ToListAsync(),
            ListaFormaPago    = await _db.FormasPago.OrderBy(x => x.Descripcion).ToListAsync(),
            ListaMetodoPago   = await _db.MetodosPago.OrderBy(x => x.Descripcion).ToListAsync(),
            ListaRegimenFiscal = await _db.RegimenesFiscales.OrderBy(x => x.Descripcion).ToListAsync(),
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Generar(FacturacionViewModel vm)
    {
        var detalles = await _db.VDetalles
            .Where(v => v.serie == vm.SerieRecibo && v.recibo == vm.FolioRecibo)
            .ToListAsync();

        var conceptos = detalles.Select(d => (
            d.Concepto, d.Importe, d.ClaveSat, d.UnidadSat, d.Partida ?? "")).ToList();

        var resultado = _fac.Timbrar(
            vm.RFC, vm.RazonSocialCliente, vm.CPReceptor,
            vm.UsoCFDI, vm.FormaPago, vm.MetodoPago, vm.RegimenFiscal,
            vm.SerieRecibo, vm.FolioRecibo,
            vm.Subtotal, vm.Total, conceptos!);

        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Mensaje;
            return RedirectToAction("Index", new { serie = vm.SerieRecibo, folio = vm.FolioRecibo });
        }

        // Marcar recibo como facturado
        await _db.Database.ExecuteSqlRawAsync(
            "UPDATE ReciboMaestro SET SerieFacturado={0}, Facturado=1, cancelado='F' WHERE Serie={1} AND Folio={2}",
            $"{resultado.SerieFactura}{resultado.FolioFactura}", vm.SerieRecibo, vm.FolioRecibo);

        // Actualizar folio ventas
        await _db.Database.ExecuteSqlRawAsync(
            "UPDATE FolioVentas SET Numero={0} WHERE IDCaja={1}", resultado.FolioFactura, IDCaja);

        TempData["Success"] = $"Factura {resultado.SerieFactura}-{resultado.FolioFactura} generada exitosamente.";
        return RedirectToAction("Index", "Recibos");
    }
}
