using CajaActopan.Data;
using CajaActopan.Helpers;
using CajaActopan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CajaActopan.Controllers;

[Authorize]
public class RecibosController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;
    public RecibosController(AppDbContext db, IConfiguration cfg) { _db = db; _cfg = cfg; }

    private int IDCaja  => int.Parse(User.FindFirst("IDCaja")!.Value);
    private int IDDepto => int.Parse(User.FindFirst("IDDepartamento")!.Value);

    public IActionResult Index() => View(new RecibosIndexViewModel
    {
        FechaInicio = DateTime.Today,
        FechaFin    = DateTime.Today,
        TextoCaja   = IDCaja.ToString(),
    });

    [HttpPost]
    public async Task<IActionResult> Buscar(RecibosIndexViewModel vm)
    {
        var query = _db.RecibosMaestro.AsQueryable();

        // Cajero del depto 7 solo ve sus recibos
        if (IDDepto == 7) query = query.Where(r => r.IDDepartamento == 7);

        if (vm.UsarFiltroFolio && !string.IsNullOrEmpty(vm.FiltroSerie) && vm.FiltroFolio.HasValue)
        {
            int idCajaFiltro = string.IsNullOrEmpty(vm.TextoCaja) ? IDCaja : int.Parse(vm.TextoCaja);
            query = query.Where(r => r.Serie == vm.FiltroSerie && r.Folio == vm.FiltroFolio.Value
                                     && r.Caja == idCajaFiltro.ToString());
        }
        else
        {
            int idCajaFiltro = string.IsNullOrEmpty(vm.TextoCaja) ? IDCaja : int.Parse(vm.TextoCaja);
            query = query.Where(r =>
                r.Fecha >= vm.FechaInicio && r.Fecha <= vm.FechaFin
                && r.Caja == idCajaFiltro.ToString());
        }

        var lista = await query.OrderBy(r => r.IdReciboMaestro).ToListAsync();
        vm.Recibos = new();
        foreach (var r in lista)
        {
            var depto = await _db.Departamentos.FindAsync(r.IDDepartamento);
            vm.Recibos.Add(new ReciboResumen
            {
                IdReciboMaestro  = r.IdReciboMaestro,
                Fecha            = r.Fecha,
                Serie            = r.Serie,
                Folio            = r.Folio,
                Nombre           = r.Nombre,
                Departamento     = depto?.Nombre ?? "",
                Total            = r.Total,
                Cancelado        = r.Cancelado,
                MotivoCancelacion = r.MotivoCancelacion,
            });
        }
        return View("Index", vm);
    }

    // Cancelar recibo (y opcionalmente la OI)
    [HttpPost]
    public async Task<IActionResult> Cancelar(string serie, int folio, string motivo, bool cancelarOrden)
    {
        var recibo = await _db.RecibosMaestro.FirstOrDefaultAsync(r => r.Serie == serie && r.Folio == folio);
        if (recibo == null) return Json(new { ok = false, msg = "Recibo no encontrado" });
        if (recibo.Cancelado == "F") return Json(new { ok = false, msg = "Recibo facturado: cancela primero la factura." });
        if (recibo.Cancelado == "C") return Json(new { ok = false, msg = "Recibo ya cancelado." });

        recibo.Cancelado = "C";
        recibo.MotivoCancelacion = motivo;
        await _db.SaveChangesAsync();

        // Restaurar OI a estado A si existe y no se pide cancelar
        if (!string.IsNullOrEmpty(recibo.SerieOrdIngreso) && recibo.FolioOrdIngreso > 0)
        {
            var nuevoEstado = cancelarOrden ? "C" : "A";
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE EncCotizaciones SET Estado={0}, MotivoCancelacion={1} WHERE Serie={2} AND Folio={3}",
                nuevoEstado, motivo, recibo.SerieOrdIngreso, recibo.FolioOrdIngreso);
        }
        return Json(new { ok = true });
    }

    // Marcar como facturado manualmente
    [HttpPost]
    public async Task<IActionResult> MarcarFacturado(string serie, int folio, string serieFactura)
    {
        await _db.Database.ExecuteSqlRawAsync(
            "UPDATE ReciboMaestro SET SerieFacturado={0}, Facturado=1, cancelado='F' WHERE Serie={1} AND Folio={2}",
            serieFactura, serie, folio);
        return Json(new { ok = true });
    }

    // Desmarcar facturado
    [HttpPost]
    public async Task<IActionResult> DesmarcarFacturado(string serie, int folio)
    {
        await _db.Database.ExecuteSqlRawAsync(
            "UPDATE ReciboMaestro SET SerieFacturado='', Facturado=0, cancelado='A' WHERE Serie={0} AND Folio={1}",
            serie, folio);
        return Json(new { ok = true });
    }

    // Reimprimir recibo como PDF
    public async Task<IActionResult> Reimprimir(string serie, int folio)
    {
        var recibo = await _db.RecibosMaestro.FirstOrDefaultAsync(r => r.Serie == serie && r.Folio == folio);
        if (recibo == null) return NotFound();

        int idCajaNum = int.TryParse(recibo.Caja, out var c) ? c : IDCaja;
        var detalles = await _db.VDetalles
            .Where(v => v.IDCaja == idCajaNum && v.serie == serie && v.recibo == folio && v.catastral == " ")
            .ToListAsync();

        var empresa = await _db.Empresas.FirstOrDefaultAsync();
        if (empresa == null) return NotFound();

        var apertura = await _db.Aperturas
            .Where(a => a.IDCaja == idCajaNum && a.Fecha == recibo.Fecha!.Value.Date)
            .FirstOrDefaultAsync();
        string cajero = "";
        if (apertura?.IDUser != null)
        {
            var u = await _db.Usuarios.FindAsync(apertura.IDUser);
            cajero = u?.Username ?? "";
        }

        string logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "Logo_Actopan.JPG");
        var pdf = PdfRecibo.Generar(recibo, detalles, empresa, cajero,
            _cfg["AppSettings:Telefono"] ?? "",
            _cfg["AppSettings:Horarios"] ?? "", logoPath);
        return File(pdf, "application/pdf", $"Recibo_{serie}{folio}.pdf");
    }
}
