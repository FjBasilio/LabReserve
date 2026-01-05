using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LabReserve.Repositories;
using LabReserve.Models;

namespace LabReserve.Controllers;

[Authorize(Roles = "Admin")]
public class RecursosController : Controller
{
    private readonly RecursoRepository _repo;
    private readonly ReservaRepository _reservaRepo;

    public RecursosController(RecursoRepository repo, ReservaRepository reservaRepo)
    {
        _repo = repo;
        _reservaRepo = reservaRepo;
    }

    public IActionResult Index()
    {
        var recursos = _repo.ObtenerTodos();
        return View(recursos);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Create(Recurso recurso)
    {
        if (ModelState.IsValid)
        {
            _repo.Crear(recurso);
            
            // Get the created resource to get its ID (though Creamos just executes, it works better if we can get ID back)
            // For now, let's assume we can fetch it by name or just skip the exact ID if we don't have scope_identity.
            // Actually, let's just log it if we can.
            var created = _repo.ObtenerTodos().FirstOrDefault(r => r.Nombre == recurso.Nombre);
            if (created != null)
            {
                _repo.RegistrarMantenimiento(created.Id, null, created.Estado, "Registro inicial del recurso.");
            }
            
            return RedirectToAction(nameof(Index));
        }
        return View(recurso);
    }

    public IActionResult Edit(int id)
    {
        var recurso = _repo.ObtenerPorId(id);
        if (recurso == null) return NotFound();
        return View(recurso);
    }

    [HttpPost]
    public IActionResult Edit(Recurso recurso, string? observaciones)
    {
        if (ModelState.IsValid)
        {
            var existing = _repo.ObtenerPorId(recurso.Id);
            if (existing != null && existing.Estado != recurso.Estado)
            {
                _repo.RegistrarMantenimiento(recurso.Id, existing.Estado, recurso.Estado, observaciones ?? "Cambio de estado manual.");
            }

            _repo.Actualizar(recurso);
            return RedirectToAction(nameof(Index));
        }
        return View(recurso);
    }

    public IActionResult Historial(int id)
    {
        var recurso = _repo.ObtenerPorId(id);
        if (recurso == null) return NotFound();

        ViewBag.RecursoNombre = recurso.Nombre;
        var historial = _repo.ObtenerHistorial(id);
        return View(historial);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        _repo.Eliminar(id);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Mantenimiento(int id)
    {
        var recurso = _repo.ObtenerPorId(id);
        if (recurso == null) return NotFound();
        
        var model = new Mantenimiento { RecursoId = recurso.Id, RecursoNombre = recurso.Nombre };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult Mantenimiento(Mantenimiento model, bool CancelarFuturas)
    {
        var recurso = _repo.ObtenerPorId(model.RecursoId);
        if (recurso == null) return NotFound();

        model.EstadoAnterior = recurso.Estado;

        // Registrar Mantenimiento (Updates Resource to Inactive)
        _repo.RegistrarMantenimiento(model.RecursoId, model.EstadoAnterior, model.EstadoNuevo, model.Observaciones);

        if (CancelarFuturas)
        {
            // Fetch CONFIRMED reservations for this resource beyond today (or all pending?)
            // Requirement says "impedir o cancelar".
            // We'll get all future confirmed reservations.
            // Since we don't have a specific "ObtenerFuturas", we can filter 'ObtenerTodas' or add a method.
            // Filtering 'ObtenerTodas' (efficient enough for now).
            var reservas = _reservaRepo.ObtenerTodas()
                            .Where(r => r.RecursoId == model.RecursoId 
                                     && r.Estado == "Confirmada" 
                                     && r.FechaInicio > DateTime.Now);
            
            foreach(var r in reservas)
            {
                _reservaRepo.Cancelar(r.Id, $"Mantenimiento: {model.Observaciones}");
            }
        }

        return RedirectToAction(nameof(Index));
    }
}
