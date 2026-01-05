using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using LabReserve.Data;
using LabReserve.Repositories;
using LabReserve.Models;

namespace LabReserve.Controllers;

public class AccountController : Controller
{
    private readonly UsuarioRepository _repo;

    public AccountController(UsuarioRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string correo, string password)
    {
        var user = _repo.ObtenerPorCorreo(correo);

        if (user != null && SecurityHelper.VerifyPassword(password, user.PasswordHash))
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Nombre),
                new Claim(ClaimTypes.Email, user.Correo),
                new Claim(ClaimTypes.Role, user.Rol),
                new Claim("Id", user.Id.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties { IsPersistent = true };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            return RedirectToAction("Index", "Home");
        }

        ViewBag.Error = "Credenciales inválidas";
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [Authorize]
    [HttpPost]
    public IActionResult ChangePassword(ChangePasswordViewModel model)
    {
        if (ModelState.IsValid)
        {
            var userIdClaim = User.FindFirst("Id");
            if (userIdClaim == null) return RedirectToAction("Login");

            var userId = int.Parse(userIdClaim.Value);
            var user = _repo.ObtenerPorId(userId);

            if (user != null && SecurityHelper.VerifyPassword(model.CurrentPassword, user.PasswordHash))
            {
                var newHash = SecurityHelper.HashPassword(model.NewPassword);
                _repo.CambiarPassword(userId, newHash);
                TempData["Success"] = "Contraseña actualizada correctamente.";
                return View();
            }
            else
            {
                ModelState.AddModelError("", "La contraseña actual es incorrecta.");
            }
        }
        return View(model);
    }
}
