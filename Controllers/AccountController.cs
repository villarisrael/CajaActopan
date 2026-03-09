using CajaActopan.Data;
using CajaActopan.Helpers;
using CajaActopan.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CajaActopan.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    public AccountController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Login()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Caja");
        ViewBag.Cajas = await _db.Cajas.OrderBy(c => c.Nombre).ToListAsync();
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewBag.Cajas = await _db.Cajas.OrderBy(c => c.Nombre).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        var passHash = MD5Helper.Hash(model.Password);
        var user = await _db.Usuarios
            .FirstOrDefaultAsync(u => u.Username == model.Username && u.Password == passHash);

        if (user == null)
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View(model);
        }

        var caja = await _db.Cajas.FindAsync(model.IDCaja);
        if (caja == null)
        {
            ModelState.AddModelError("IDCaja", "Caja no encontrada.");
            return View(model);
        }

        var depto = await _db.Departamentos.FindAsync(user.IDDepartamento);

        // Registrar apertura si no existe hoy
        var hoy = DateTime.Today;
        var apertura = await _db.Aperturas
            .FirstOrDefaultAsync(a => a.IDCaja == model.IDCaja && a.Fecha == hoy);
        if (apertura == null)
        {
            _db.Aperturas.Add(new Apertura
            {
                Fecha = hoy,
                HoraApe = DateTime.Now.TimeOfDay,
                HoraCier = DateTime.Now.TimeOfDay,
                IDCaja = model.IDCaja,
                IDUser = user.UserID,
                cerrado = false
            });
            await _db.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("IDCaja", model.IDCaja.ToString()),
            new("NombreCaja", caja.Nombre),
            new("SerieCaja", caja.Serie ?? ""),
            new("IDDepartamento", user.IDDepartamento.ToString()),
            new("NombreDepartamento", depto?.Nombre ?? ""),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

        return RedirectToAction("Index", "Caja");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
