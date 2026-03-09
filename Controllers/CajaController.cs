using CajaActopan.Data;
using CajaActopan.Helpers;
using CajaActopan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CajaActopan.Controllers;

[Authorize]
public class CajaController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;
    private const string SESSION_CARRITO = "carrito";
    private const string SESSION_ORDEN   = "ordenActual";

    public CajaController(AppDbContext db, IConfiguration cfg)
    { _db = db; _cfg = cfg; }

    // ── Claims helpers ──────────────────────────────────────────────
    private int IDCaja      => int.Parse(User.FindFirst("IDCaja")!.Value);
    private int IDDepto     => int.Parse(User.FindFirst("IDDepartamento")!.Value);
    private string SerieCaja => User.FindFirst("SerieCaja")!.Value;

    // ── GET /Caja ───────────────────────────────────────────────────
    public async Task<IActionResult> Index()
    {
        var caja   = await _db.Cajas.FindAsync(IDCaja);
        var carrito = LeerCarrito();
        var ordenSesion = LeerOrdenSesion();

        // Conceptos del departamento
        var conceptos = await ConceptosPorDepartamento(IDDepto);

        var vm = new CajaIndexViewModel
        {
            NombreCaja = caja?.Nombre ?? "",
            Serie = caja?.Serie ?? "",
            ProximoFolio = (caja?.Folio ?? 0) + 1,
            Conceptos = conceptos,
            Carrito = carrito,
            Nombre = ordenSesion?.Nombre ?? "",
            VieneDeCotizacion = ordenSesion != null,
            SerieOrden = ordenSesion?.Serie,
            FolioOrden = ordenSesion?.Folio ?? 0,
            IdCotizacion = ordenSesion?.IdCotizacion ?? 0,
            IdDepartamento = IDDepto,
        }; 
        return View(vm);
    }

    // ── POST: agregar concepto al carrito ───────────────────────────
    [HttpPost]
    public async Task<IActionResult> AgregarConcepto([FromBody] AgregarConceptoRequest req)
    {
        var detalle = await _db.Detalles.FindAsync(req.ClaveN5);
        if (detalle == null) return Json(new { ok = false, msg = "Concepto no encontrado" });

        double ivaPct = double.Parse(_cfg["AppSettings:IVA"] ?? "0");
        var precio = req.MontoOverride ?? detalle.Monto;
        var ivaImporte = detalle.Iva ? Math.Round(precio * req.Cantidad * (decimal)(ivaPct / 100), 2) : 0;

        var item = new ItemCarrito
        {
            ClaveN5       = req.ClaveN5.ToString(),
            Concepto      = detalle.ConceptoPartida ?? detalle.Concepto,
            Cantidad      = req.Cantidad,
            PrecioUnitario = precio,
            CobraIva      = detalle.Iva,
            ImporteIva    = ivaImporte,
            ClaveSat      = detalle.ClaveSat,
            UnidadSat     = detalle.UnidadSat,
            Partida       = detalle.Partida ?? "",
        };

        var carrito = LeerCarrito();
        carrito.Add(item);
        GuardarCarrito(carrito);

        return Json(new { ok = true, item, subtotal = carrito.Sum(x => x.PrecioUnitario * x.Cantidad), iva = carrito.Sum(x => x.ImporteIva), total = carrito.Sum(x => x.PrecioUnitario * x.Cantidad + x.ImporteIva) });
    }

    // ── POST: quitar ítem ────────────────────────────────────────────
    [HttpPost]
    public IActionResult QuitarConcepto(int idx)
    {
        var carrito = LeerCarrito();
        if (idx >= 0 && idx < carrito.Count) carrito.RemoveAt(idx);
        GuardarCarrito(carrito);
        return RedirectToAction("Index");
    }

    // ── POST: limpiar carrito ────────────────────────────────────────
    [HttpPost]
    public IActionResult Limpiar()
    {
        HttpContext.Session.Remove(SESSION_CARRITO);
        HttpContext.Session.Remove(SESSION_ORDEN);
        return RedirectToAction("Index");
    }

    // ── POST: guardar recibo ─────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> GuardarRecibo(GuardarReciboRequest req)
    {
        var carrito = LeerCarrito();
        if (!carrito.Any())
        {
            TempData["Error"] = "No hay conceptos en el carrito.";
            return RedirectToAction("Index");
        }

        var caja = await _db.Cajas.FindAsync(IDCaja);
        if (caja == null) return BadRequest();

        if (string.IsNullOrWhiteSpace(req.Nombre)) req.Nombre = "PÚBLICO EN GENERAL";

        var subtotal = carrito.Sum(x => x.PrecioUnitario * x.Cantidad);
        var iva      = carrito.Sum(x => x.ImporteIva);
        var total    = subtotal + iva;
        var folio    = caja.Folio + 1;

        // Verificar folio duplicado
        var duplicado = await _db.RecibosMaestro
            .FirstOrDefaultAsync(r => r.Serie == caja.Serie && r.Folio == folio);
        if (duplicado != null)
        {
            TempData["Error"] = $"El folio {folio} ya fue utilizado.";
            return RedirectToAction("Index");
        }

        // Obtener IDDepartamento real del concepto (o del claim)
        int idDeptoRecibo = req.VieneDeCotizacion ? req.IdDepartamento : IDDepto;

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Insertar ReciboMaestro
            var recibo = new ReciboMaestro
            {
                Fecha            = DateTime.Today,
                Serie            = caja.Serie!,
                Folio            = folio,
                Nombre           = req.Nombre,
                Direccion1       = " ",
                Direccion2       = " ",
                Ubicacion        = " ",
                Subtotal         = subtotal,
                IVA              = iva,
                Total            = total,
                Cancelado        = "A",
                Catastral        = " ",
                Caja             = caja.IdCaja.ToString(),
                IDDepartamento   = idDeptoRecibo,
                SerieOrdIngreso  = req.SerieOrden ?? " ",
                FolioOrdIngreso  = req.FolioOrden,
            };
            _db.RecibosMaestro.Add(recibo);

            // Actualizar folio en Caja
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE Caja SET Folio = {0} WHERE IdCaja = {1}", folio, IDCaja);

            await _db.SaveChangesAsync();

            // Insertar ReciboEsclavo por cada ítem
            foreach (var item in carrito)
            {
                await _db.Database.ExecuteSqlRawAsync(
                    @"INSERT INTO ReciboEsclavo (clave,recibo,concepto,cantidad,importe,iva,importeiva,serie,idcaja,catastral,montosindescuento,pordescuento,IDDepartamento)
                      VALUES ({0},{1},{2},{3},{4},{5},{6},{7},{8},' ',{9},0,{10})",
                    int.Parse(item.ClaveN5), folio, item.Concepto,
                    item.Cantidad, item.PrecioUnitario,
                    item.CobraIva ? "1" : "0",
                    item.ImporteIva, caja.Serie, IDCaja,
                    item.PrecioUnitario * item.Cantidad, idDeptoRecibo);
            }

            // Si viene de orden de ingreso → marcarla como Pagada
            if (req.VieneDeCotizacion && req.IdCotizacion > 0)
            {
                await _db.Database.ExecuteSqlRawAsync(
                    "UPDATE EncCotizaciones SET Estado='P' WHERE idcotizacion={0}", req.IdCotizacion);
            }

            await tx.CommitAsync();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "Error al guardar el recibo: " + ex.Message;
            return RedirectToAction("Index");
        }

        HttpContext.Session.Remove(SESSION_CARRITO);
        HttpContext.Session.Remove(SESSION_ORDEN);

        TempData["Success"]      = $"Recibo {caja.Serie}-{folio} guardado exitosamente.";
        TempData["UltimoSerie"]  = caja.Serie;
        TempData["UltimoFolio"]  = folio;
        return RedirectToAction("Imprimir", new { serie = caja.Serie, folio });
    }

    // ── GET: imprimir recibo PDF ────────────────────────────────────
    public async Task<IActionResult> Imprimir(string serie, int folio)
    {
        var recibo = await _db.RecibosMaestro
            .FirstOrDefaultAsync(r => r.Serie == serie && r.Folio == folio);
        if (recibo == null) return NotFound();

        var detalles = await _db.VDetalles
            .Where(v => v.IDCaja == IDCaja && v.serie == serie && v.recibo == folio && v.catastral == " ")
            .ToListAsync();

        var empresa = await _db.Empresas.FirstOrDefaultAsync();
        if (empresa == null) return NotFound();

        // Nombre del cajero
        var apertura = await _db.Aperturas
            .Where(a => a.IDCaja == IDCaja && a.Fecha == DateTime.Today)
            .FirstOrDefaultAsync();
        string cajeroNombre = "";
        if (apertura?.IDUser != null)
        {
            var u = await _db.Usuarios.FindAsync(apertura.IDUser);
            cajeroNombre = u?.Username ?? "";
        }

        string logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "Logo_Actopan.JPG");
        string telefono = _cfg["AppSettings:Telefono"] ?? "";
        string horarios = _cfg["AppSettings:Horarios"] ?? "";

        var pdf = PdfRecibo.Generar(recibo, detalles, empresa, cajeroNombre, telefono, horarios, logoPath);
        return File(pdf, "application/pdf", $"Recibo_{serie}{folio}.pdf");
    }

    // ── POST: cargar orden de ingreso en caja ───────────────────────
    [HttpPost]
    public async Task<IActionResult> CargarOrden(string serie, int folio)
    {
        var orden = await _db.EncCotizaciones
            .FirstOrDefaultAsync(e => e.Serie == serie && e.Folio == folio);
        if (orden == null) { TempData["Error"] = "Orden no encontrada."; return RedirectToAction("Index"); }
        if (orden.Estado == "C") { TempData["Error"] = "Esa orden está cancelada."; return RedirectToAction("Index"); }

        var detalles = await _db.DetCotizaciones
            .Where(d => d.idcotizacion == orden.idcotizacion).ToListAsync();

        double ivaPct = double.Parse(_cfg["AppSettings:IVA"] ?? "0");
        var carrito = new List<ItemCarrito>();
        foreach (var d in detalles)
        {
            var precio = d.importeciva; // precio con IVA incluido en la cotización
            var ivaCalc = d.civa ? Math.Round(d.subtotal * (decimal)(ivaPct / 100), 2) : 0;
            carrito.Add(new ItemCarrito
            {
                ClaveN5        = d.claveN5 ?? "",
                Concepto       = d.detalleConcepto ?? "",
                Cantidad       = d.Cantidad,
                PrecioUnitario = d.importeciva,
                CobraIva       = d.civa,
                ImporteIva     = d.importeciva - d.subtotal,
                ClaveSat       = d.calvesat ?? "",
                UnidadSat      = d.unidadsat ?? "",
            });
        }
        GuardarCarrito(carrito);

        var ordenSesion = new OrdenSesion
        {
            Serie        = orden.Serie ?? "",
            Folio        = orden.Folio,
            Nombre       = orden.Nombre ?? "",
            IdCotizacion = orden.idcotizacion ?? 0,
            IdDepartamento = orden.iddepartamto,
        };
        HttpContext.Session.SetString(SESSION_ORDEN, JsonSerializer.Serialize(ordenSesion));

        return RedirectToAction("Index");
    }

    // ── POST: cancelar recibo desde caja ────────────────────────────
    [HttpPost]
    public async Task<IActionResult> CancelarRecibo(string serie, int folio, string motivo)
    {
        var recibo = await _db.RecibosMaestro.FirstOrDefaultAsync(r => r.Serie == serie && r.Folio == folio);
        if (recibo == null) return Json(new { ok = false, msg = "Recibo no encontrado" });

        recibo.Cancelado = "C";
        recibo.MotivoCancelacion = motivo;
        await _db.SaveChangesAsync();

        // Si la orden de ingreso existe, reactivarla
        if (!string.IsNullOrEmpty(recibo.SerieOrdIngreso) && recibo.FolioOrdIngreso > 0)
        {
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE EncCotizaciones SET Estado='A' WHERE Serie={0} AND Folio={1}",
                recibo.SerieOrdIngreso, recibo.FolioOrdIngreso);
        }
        return Json(new { ok = true });
    }

    // ── Sesión helpers ───────────────────────────────────────────────
    private List<ItemCarrito> LeerCarrito()
    {
        var json = HttpContext.Session.GetString(SESSION_CARRITO);
        return string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<List<ItemCarrito>>(json)!;
    }
    private void GuardarCarrito(List<ItemCarrito> c) =>
        HttpContext.Session.SetString(SESSION_CARRITO, JsonSerializer.Serialize(c));

    private OrdenSesion? LeerOrdenSesion()
    {
        var json = HttpContext.Session.GetString(SESSION_ORDEN);
        return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<OrdenSesion>(json);
    }

    private async Task<List<Detalle>> ConceptosPorDepartamento(int idDepto)
    {
        // Dept 25 → carga de varios departamentos (igual que el original)
        var ids = idDepto == 25 ? new[] { 3, 10, 5 } : new[] { idDepto };
        return await _db.Detalles
            .Where(d => ids.Contains(d.iddepartamento))
            .OrderBy(d => d.ConceptoPartida)
            .ToListAsync();
    }

    private class OrdenSesion
    {
        public string Serie { get; set; } = "";
        public int Folio { get; set; }
        public string Nombre { get; set; } = "";
        public int IdCotizacion { get; set; }
        public int IdDepartamento { get; set; }
    }
}
