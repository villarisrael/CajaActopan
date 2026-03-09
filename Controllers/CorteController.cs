using CajaActopan.Data;
using CajaActopan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CajaActopan.Controllers;

[Authorize]
public class CorteController : Controller
{
    private readonly AppDbContext _db;
    public CorteController(AppDbContext db) => _db = db;

    private int IDCaja => int.Parse(User.FindFirst("IDCaja")!.Value);

    public IActionResult Index() => View(new CorteViewModel());

    [HttpPost]
    public async Task<IActionResult> Generar(CorteViewModel vm)
    {
        var fi = vm.FechaInicio;
        var ff = vm.FechaFin;

        // Recibos activos/pagados (no cancelados) en el rango
        var query = _db.RecibosMaestro
            .Where(r => r.Fecha >= fi && r.Fecha <= ff && r.Cancelado != "C");

        if (vm.TipoCaja == "MICAJA")
            query = query.Where(r => r.Caja == IDCaja.ToString());

        var recibos = await query.ToListAsync();

        // Agrupar por departamento
        var grupos = recibos
            .GroupBy(r => r.IDDepartamento)
            .Select(g => new
            {
                IDDepto   = g.Key,
                Num       = g.Count(),
                SubTotal  = g.Sum(r => r.Subtotal),
                Iva       = g.Sum(r => r.IVA),
                Total     = g.Sum(r => r.Total),
                Cajas     = g.Select(r => r.Caja).Distinct(),
            })
            .ToList();

        var deptos = await _db.Departamentos.ToListAsync();

        vm.Lineas = grupos.Select(g => new CorteLinea
        {
            Departamento = deptos.FirstOrDefault(d => d.IDDepartamento == g.IDDepto)?.Nombre ?? g.IDDepto.ToString(),
            Caja         = vm.TipoCaja == "TODAS" ? string.Join(", ", g.Cajas) : IDCaja.ToString(),
            NumRecibos   = g.Num,
            Subtotal     = g.SubTotal,
            Iva          = g.Iva,
            Total        = g.Total,
        }).OrderBy(l => l.Departamento).ToList();

        return View("Index", vm);
    }
}
