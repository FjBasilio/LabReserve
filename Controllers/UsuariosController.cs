using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LabReserve.Repositories;
using LabReserve.Models;
using LabReserve.Data;

namespace LabReserve.Controllers;

[Authorize(Roles = "Admin")]
public class UsuariosController : Controller
{
    private readonly UsuarioRepository _repo;
    private readonly Services.IEmailService _emailService;
    private readonly ReservaRepository _reservaRepo;

    public UsuariosController(UsuarioRepository repo, Services.IEmailService emailService, ReservaRepository reservaRepo)
    {
        _repo = repo;
        _emailService = emailService;
        _reservaRepo = reservaRepo;
    }

    public IActionResult Index()
    {
        var users = _repo.ObtenerTodos();
        return View(users);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Usuario usuario)
    {
        if (ModelState.IsValid)
        {
            // Auto-generate password
            var passwordRaw = Guid.NewGuid().ToString().Substring(0, 8);
            
            usuario.PasswordHash = SecurityHelper.HashPassword(passwordRaw);
            _repo.Crear(usuario);

            // Enviar correo con credenciales
            try 
            {
                var content = $@"
                        <p>Tu cuenta ha sido creada correctamente. A continuación te compartimos tus credenciales de acceso:</p>

                        <div style='
                            margin:20px auto;
                            padding:15px;
                            background-color:#f0f3f6;
                            border-radius:6px;
                            text-align:left;
                        '>
                            <p style='margin:5px 0;'>
                                <strong>Usuario:</strong><br />
                                {usuario.Correo}
                            </p>
                            <p style='margin:5px 0;'>
                                <strong>Contraseña:</strong><br />
                                {passwordRaw}
                            </p>
                        </div>

                        <p style='font-size:14px; color:#777;'>
                            Por seguridad, te recomendamos cambiar tu contraseña al iniciar sesión.
                        </p>";

                var body = _emailService.GetEmailTemplate("¡Bienvenido a LabReserve!", usuario.Nombre, content);
                
                await _emailService.SendEmailAsync(usuario.Correo, "Bienvenido a LabReserve", body);

                TempData["Success"] = "Usuario creado exitosamente. Se ha enviado un correo con las credenciales.";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enviando correo (Graph): {ex.Message}");
                TempData["Success"] = "Usuario creado, pero hubo un error enviando el correo.";
            }

            return RedirectToAction(nameof(Index));
        }
        return View(usuario);
    }

    public IActionResult Edit(int id)
    {
        var user = _repo.ObtenerPorId(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost]
    public IActionResult Edit(Usuario usuario, string? password)
    {
        if (ModelState.IsValid)
        {
            // If password is provided, re-hash it. Otherwise keep existing (need to fetch it first or handle carefully)
            // Ideally, we fetch the existing user to keep the old password if new one is empty
            var existingUser = _repo.ObtenerPorId(usuario.Id);
            if (existingUser == null) return NotFound();

            if (!string.IsNullOrEmpty(password))
            {
                usuario.PasswordHash = SecurityHelper.HashPassword(password);
            }
            else
            {
                usuario.PasswordHash = existingUser.PasswordHash;
            }

            _repo.Actualizar(usuario);
            return RedirectToAction(nameof(Index));
        }
        return View(usuario);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var reservations = _reservaRepo.ObtenerPorUsuario(id);
        if (reservations.Any())
        {
             TempData["Error"] = "No se puede eliminar el usuario porque tiene reservaciones registradas. Debe eliminar las reservaciones primero.";
             return RedirectToAction(nameof(Index));
        }

        _repo.Eliminar(id);
        return RedirectToAction(nameof(Index));
    }
}
