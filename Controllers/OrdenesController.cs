using CajaActopan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace CajaActopan.Controllers;

[Authorize]
public class OrdenesController : Controller
{
    private readonly IConfiguration _cfg;
    public OrdenesController(IConfiguration cfg) => _cfg = cfg;

    private int IDDepto => int.Parse(User.FindFirst("IDDepartamento")!.Value);
    private string ConnStr => _cfg.GetConnectionString("CobroDefault")!;

    public IActionResult Index() => View(new OrdenesIndexViewModel
    {
        FechaInicio = DateTime.Today,
        FechaFin = DateTime.Today,
    });

    [HttpPost]
    public async Task<IActionResult> Buscar(OrdenesIndexViewModel vm)
    {
        var hoy = DateTime.Today;
        vm.Ordenes = new();

        // ── 1. Construir SQL de búsqueda ────────────────────────────
        string sqlOrdenes;
        var parameters = new List<SqlParameter>();

        if (vm.UsarFiltroFolio && !string.IsNullOrEmpty(vm.FiltroSerie) && vm.FiltroFolio.HasValue)
        {
            sqlOrdenes = @"
                SELECT  e.idcotizacion, e.Serie, e.Folio, e.Nombre,
                       e.subtotal, e.iva, e.Total, e.Estado, e.Fecha,
                       e.iddepartamto, e.MotivoCancelacion,
                       d.Nombre AS NombreDepto,
                       ISNULL(c.dias, 9999) AS DiasCAD
                FROM [dbo].[EncCotizaciones] e
                LEFT JOIN [dbo].[Departamentos]      d ON d.IDDepartamento = e.iddepartamto
                LEFT JOIN [dbo].[CaducidadCotizacion] c ON c.idDepartamento = e.iddepartamto
                ";

       
            //if (IDDepto != 1)
            //{
            //    sqlOrdenes += " where e.iddepartamto = @depto";
            //    parameters.Add(new SqlParameter("@depto", IDDepto));
            //}
        }
        else
        {
            
            sqlOrdenes = @"
                SELECT  e.idcotizacion, e.Serie, e.Folio, e.Nombre,
                       e.subtotal, e.iva, e.Total, e.Estado, e.Fecha,
                       e.iddepartamto, e.MotivoCancelacion,
                       d.Nombre AS NombreDepto,
                       ISNULL(c.dias, 9999) AS DiasCAD
                FROM [dbo].[EncCotizaciones] e
                LEFT JOIN [dbo].[Departamentos]      d ON d.IDDepartamento = e.iddepartamto
                LEFT JOIN [dbo].[CaducidadCotizacion] c ON c.idDepartamento = e.iddepartamto
                WHERE e.Fecha>= @fi AND e.Fecha<= @ff";

            parameters.Add(new SqlParameter("@fi", vm.FechaInicio));
            parameters.Add(new SqlParameter("@ff", vm.FechaFin));

            //if (IDDepto != 1)
            //{
            //    sqlOrdenes += " AND e.iddepartamto = @depto";
            //    parameters.Add(new SqlParameter("@depto", IDDepto));
            //}
        }

        sqlOrdenes += " ORDER BY e.idcotizacion ASC";

        // ── 2. Ejecutar con SqlClient ────────────────────────────────
        using var cn = new SqlConnection(ConnStr);
        await cn.OpenAsync();

        using var cmd = new SqlCommand(sqlOrdenes, cn);
        cmd.Parameters.AddRange(parameters.ToArray());

        using var rd = await cmd.ExecuteReaderAsync();

        var caducarIds = new List<int>();

        while (await rd.ReadAsync())
        {
            int idCot = rd.GetInt32(rd.GetOrdinal("idcotizacion"));
            string serie = rd.IsDBNull(rd.GetOrdinal("Serie")) ? "" : rd.GetString(rd.GetOrdinal("Serie"));
            int folio = rd.GetInt32(rd.GetOrdinal("Folio"));
            string nombre = rd.IsDBNull(rd.GetOrdinal("Nombre")) ? "" : rd.GetString(rd.GetOrdinal("Nombre"));
            decimal total = rd.GetDecimal(rd.GetOrdinal("Total"));
            DateTime fecha = rd.GetDateTime(rd.GetOrdinal("Fecha"));
            string estado = rd.IsDBNull(rd.GetOrdinal("Estado")) ? "A" : rd.GetString(rd.GetOrdinal("Estado"));
            string depto = rd.IsDBNull(rd.GetOrdinal("NombreDepto")) ? rd.GetInt32(rd.GetOrdinal("iddepartamto")).ToString()
                                                                          : rd.GetString(rd.GetOrdinal("NombreDepto"));
            int diasCad = rd.GetInt32(rd.GetOrdinal("DiasCAD"));

            // Validar caducidad
            int diasTrans = (hoy - fecha.Date).Days;
            if (diasTrans > diasCad && estado == "A")
            {
                estado = "C";
                caducarIds.Add(idCot);
            }

            vm.Ordenes.Add(new OrdenResumen
            {
                Fecha = fecha,
                Serie = serie,
                Folio = folio,
                Nombre = nombre,
                Departamento = depto,
                Total = total,
                Estado = estado,
                IdCotizacion = idCot,
            });
        }
        rd.Close();

        // ── 3. Marcar caducadas en BD (fuera del reader) ─────────────
        foreach (var id in caducarIds)
        {
            using var cmdUpd = new SqlCommand(
                "UPDATE [dbo].[EncCotizaciones] SET Estado='C' WHERE idcotizacion=@id", cn);
            cmdUpd.Parameters.AddWithValue("@id", id);
            await cmdUpd.ExecuteNonQueryAsync();
        }

        return View("Index", vm);
    }

    // ── Cancelar orden de ingreso ────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Cancelar(int idCotizacion, string motivo)
    {
        using var cn = new SqlConnection(ConnStr);
        await cn.OpenAsync();
        using var cmd = new SqlCommand(
            "UPDATE [dbo].[EncCotizaciones] SET Estado='C', MotivoCancelacion=@mot WHERE idcotizacion=@id", cn);
        cmd.Parameters.AddWithValue("@mot", motivo ?? "");
        cmd.Parameters.AddWithValue("@id", idCotizacion);
        await cmd.ExecuteNonQueryAsync();
        return Json(new { ok = true });
    }
}