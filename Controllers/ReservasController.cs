using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using LabReserve.Repositories;
using LabReserve.Models;
using System.Security.Claims;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LabReserve.Controllers;

[Authorize]
public class ReservasController : Controller
{
    private readonly ReservaRepository _reservaRepo;
    private readonly RecursoRepository _recursoRepo;
    private readonly LabReserve.Services.IEmailService _emailService;
    private readonly LabReserve.Repositories.UsuarioRepository _userRepo; // Need to fetch user email

    public ReservasController(ReservaRepository reservaRepo, RecursoRepository recursoRepo, LabReserve.Services.IEmailService emailService, LabReserve.Repositories.UsuarioRepository userRepo)
    {
        _reservaRepo = reservaRepo;
        _recursoRepo = recursoRepo;
        _emailService = emailService;
        _userRepo = userRepo;
    }

    public IActionResult MisReservas()
    {
        var claim = User.FindFirst("Id");
        if (claim == null) return RedirectToAction("Index", "Home"); 

        var userId = int.Parse(claim.Value);
        var reservas = _reservaRepo.ObtenerPorUsuario(userId);
        return View(reservas);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Index()
    {
        var reservas = _reservaRepo.ObtenerTodas();
        return View(reservas);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int id)
    {
        var reserva = _reservaRepo.ObtenerPorId(id); 
        if (reserva == null) return NotFound();

        _reservaRepo.ActualizarEstado(id, "Confirmada");
        
        // Notify User
        var user = _userRepo.ObtenerPorId(reserva.UsuarioId);
        if (user != null && !string.IsNullOrEmpty(user.Correo))
        {
             var recurso = _recursoRepo.ObtenerPorId(reserva.RecursoId);
             var nombreRecurso = recurso?.Nombre ?? "Recurso";
             
             var subject = "Reserva Aprobada - LabReserve";
             var content = $"<p>Buenas noticias, su reserva para <b>{nombreRecurso}</b> ha sido <b>APROBADA</b> por un administrador.</p><p><b>Fecha:</b> {reserva.FechaInicio} a {reserva.FechaFin}</p>";
             var body = _emailService.GetEmailTemplate("Reserva Aprobada", user.Nombre, content);
             
             await _emailService.SendEmailAsync(user.Correo, subject, body);
        }
        
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id)
    {
        var reserva = _reservaRepo.ObtenerPorId(id);
        if (reserva == null) return NotFound();

        _reservaRepo.ActualizarEstado(id, "Rechazada");
        
        // Notify User
        var user = _userRepo.ObtenerPorId(reserva.UsuarioId);
        if (user != null && !string.IsNullOrEmpty(user.Correo))
        {
             var recurso = _recursoRepo.ObtenerPorId(reserva.RecursoId);
             var nombreRecurso = recurso?.Nombre ?? "Recurso";
             
             var subject = "Reserva Rechazada - LabReserve";
             var content = $"<p>Lo sentimos, su reserva para <b>{nombreRecurso}</b> ha sido <b>RECHAZADA</b> por un administrador.</p><p><b>Fecha:</b> {reserva.FechaInicio} a {reserva.FechaFin}</p>";
             var body = _emailService.GetEmailTemplate("Reserva Rechazada", user.Nombre, content);
             
             await _emailService.SendEmailAsync(user.Correo, subject, body);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id, string motivo)
    {
        var claim = User.FindFirst("Id");
        if (claim == null) return RedirectToAction("Index", "Home");

        var userId = int.Parse(claim.Value);
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

        var reserva = _reservaRepo.ObtenerTodas().FirstOrDefault(r => r.Id == id);
        if (reserva == null) return NotFound();

        // Standard user constraints: Own booking and future only
        if (userRole != "Admin")
        {
            if (reserva.UsuarioId != userId)
            {
                TempData["Error"] = "No tienes permiso para cancelar esta reserva.";
                return RedirectToAction(nameof(MisReservas));
            }

            if (reserva.FechaInicio < DateTime.Now)
            {
                TempData["Error"] = "No se pueden cancelar reservas que ya han pasado o están en curso.";
                return RedirectToAction(nameof(MisReservas));
            }
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Error"] = "Debe proporcionar un motivo para la cancelación.";
            if (userRole == "Admin") return RedirectToAction(nameof(Index));
            return RedirectToAction(nameof(MisReservas));
        }

        _reservaRepo.Cancelar(id, motivo);
        TempData["Success"] = "Reserva cancelada exitosamente.";

        // Phase 15: Notify User if Admin cancelled
        if (userRole == "Admin")
        {
            var user = _userRepo.ObtenerPorId(reserva.UsuarioId);
            if (user != null && !string.IsNullOrEmpty(user.Correo))
            {
                var subject = "Cancelación de Reserva - LabReserve";
                var bodyContent = $"<p>Su reserva para el recurso ha sido cancelada por un administrador.</p><p><b>Motivo:</b> {motivo}</p>";
                var body = _emailService.GetEmailTemplate("Reserva Cancelada", user.Nombre, bodyContent);
                await _emailService.SendEmailAsync(user.Correo, subject, body);
            }
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(MisReservas));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkCancel(List<int> selectedIds, string motivo)
    {
        if (selectedIds == null || !selectedIds.Any())
        {
            TempData["Error"] = "No se seleccionaron reservas.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Error"] = "Debe proporcionar un motivo para la cancelación masiva.";
            return RedirectToAction(nameof(Index));
        }

        int count = 0;
        foreach (var id in selectedIds)
        {
            var reserva = _reservaRepo.ObtenerTodas().FirstOrDefault(r => r.Id == id);
            if (reserva != null && reserva.Estado == "Confirmada")
            {
                _reservaRepo.Cancelar(id, motivo);
                count++;
                
                // Phase 15: Notify User
                var user = _userRepo.ObtenerPorId(reserva.UsuarioId);
                if (user != null && !string.IsNullOrEmpty(user.Correo))
                {
                   var subject = "Cancelación de Reserva - LabReserve";
                   var bodyContent = $"<p>Su reserva para el recurso ha sido cancelada por un administrador.</p><p><b>Motivo:</b> {motivo}</p>";
                   var body = _emailService.GetEmailTemplate("Reserva Cancelada", user.Nombre, bodyContent);
                   await _emailService.SendEmailAsync(user.Correo, subject, body);
                }
            }
        }

        TempData["Success"] = $"{count} reservas canceladas exitosamente.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Create(DateTime? start, DateTime? end)
    {
        var recursos = _recursoRepo.ObtenerTodos().Where(r => r.Activo);
        var viewModel = new CrearReservaViewModel
        {
            Recursos = new SelectList(recursos, "Id", "Nombre"),
            Fecha = start?.Date ?? DateTime.Today,
            HoraInicio = start?.TimeOfDay ?? new TimeSpan(8, 0, 0),
            HoraFin = end?.TimeOfDay ?? new TimeSpan(9, 0, 0)
        };
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CrearReservaViewModel model)
    {
        if (ModelState.IsValid)
        {
            var inicio = model.Fecha.Add(model.HoraInicio);
            var fin = model.Fecha.Add(model.HoraFin);

            if (inicio < DateTime.Now)
            {
                ModelState.AddModelError("", "La fecha y hora de inicio deben ser posteriores al momento actual.");
            }
            else if (inicio >= fin)
            {
                ModelState.AddModelError("", "La hora de fin debe ser mayor a la de inicio.");
            }
            else if (_reservaRepo.VerificarDisponibilidad(model.RecursoId, inicio, fin))
            {
                var claim = User.FindFirst("Id");
                if (claim != null)
                {
                    var userId = int.Parse(claim.Value);
                    
                    // Phase 19: Role-based Priority
                    // Admin/Docente -> Confirmada automatically
                    // Alumno (others) -> Pendiente
                    string estadoInicial = "Pendiente";
                    if (User.IsInRole("Admin") || User.IsInRole("Docente"))
                    {
                        estadoInicial = "Confirmada";
                    }

                    // Generate Folio
                    // Format: REV-YYYY-XXXXXXXX (8 random chars)
                    var year = DateTime.Now.Year;
                    var randomSuffix = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
                    var folio = $"REV-{year}-{randomSuffix}";

                    var reserva = new Reserva
                    {
                        UsuarioId = userId,
                        RecursoId = model.RecursoId,
                        FechaInicio = inicio,
                        FechaFin = fin,
                        Estado = estadoInicial,
                        Folio = folio
                    };

                    _reservaRepo.Crear(reserva);

                    // Notify User
                    var user = _userRepo.ObtenerPorId(userId);
                    if (user != null && !string.IsNullOrEmpty(user.Correo))
                    {
                        var recurso = _recursoRepo.ObtenerPorId(model.RecursoId);
                        var nombreRecurso = recurso?.Nombre ?? "Recurso";
                        
                        string subject;
                        string title;
                        string content;

                        if (estadoInicial == "Confirmada")
                        {
                            subject = "Confirmación de Reserva - LabReserve";
                            title = "Reserva Confirmada";
                            content = $"<p>Su reserva para <b>{nombreRecurso}</b> ha sido confirmada automáticamente.</p><p><b>Fecha:</b> {inicio} a {fin}</p>";
                        }
                        else
                        {
                            subject = "Solicitud de Reserva Recibida - LabReserve";
                            title = "Solicitud Recibida";
                            content = $"<p>Su solicitud de reserva para <b>{nombreRecurso}</b> ha sido recibida y está <b>Pendiente de Aprobación</b>.</p><p><b>Fecha:</b> {inicio} a {fin}</p><p>Le notificaremos cuando sea procesada.</p>";
                        }

                        var body = _emailService.GetEmailTemplate(title, user.Nombre, content);
                        await _emailService.SendEmailAsync(user.Correo, subject, body);
                    }
                    
                    TempData["Success"] = estadoInicial == "Confirmada" ? "Reserva confirmada correcta y automáticamente." : "Reserva solicitada. Pendiente de aprobación.";

                    return RedirectToAction(nameof(MisReservas));
                }
            }
            else
            {
                ModelState.AddModelError("", "El recurso no está disponible en el horario seleccionado.");
            }
        }

        var recursos = _recursoRepo.ObtenerTodos().Where(r => r.Activo);
        model.Recursos = new SelectList(recursos, "Id", "Nombre", model.RecursoId);
        return View(model);
    }

    public IActionResult Calendario()
    {
        return View();
    }

    public IActionResult GetReservas(DateTime start, DateTime end)
    {
        var reservas = _reservaRepo.ObtenerPorRango(start, end)
                                   .Where(r => r.Estado != "Cancelada" && r.Estado != "Rechazada");
        
        // Phase 14: Filter visibility
        if (!User.IsInRole("Admin"))
        {
            var claim = User.FindFirst("Id");
            if (claim != null)
            {
                var userId = int.Parse(claim.Value);
                // Filtering dynamic objects (Dapper returns IEnumerable<dynamic>)
                reservas = reservas.Where(r => r.UsuarioId == userId);
            }
        }

        var eventos = reservas.Select(r => new
        {
            title = $"{r.RecursoNombre} - {r.UsuarioNombre}",
            start = ((DateTime)r.FechaInicio).ToString("yyyy-MM-ddTHH:mm:ss"),
            end = ((DateTime)r.FechaFin).ToString("yyyy-MM-ddTHH:mm:ss"),
            color = "#0d6efd" // Bootstrap primary
        });
        return Json(eventos);
    }
}
