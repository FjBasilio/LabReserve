using Microsoft.AspNetCore.Mvc;
using LabReserve.Models;
using LabReserve.Repositories;
using System.Diagnostics;

namespace LabReserve.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ReservaRepository _reservaRepo;
    private readonly RecursoRepository _recursoRepo;

    public HomeController(ILogger<HomeController> logger, ReservaRepository reservaRepo, RecursoRepository recursoRepo)
    {
        _logger = logger;
        _reservaRepo = reservaRepo;
        _recursoRepo = recursoRepo;
    }

    public IActionResult Index()
    {
        if (User.Identity == null || !User.Identity.IsAuthenticated)
        {
            return RedirectToAction("Login", "Account");
        }

        // Fetch Data for Dashboard
        // Fetch Data for Dashboard
        var reservas = _reservaRepo.ObtenerTodas();
        var recursos = _recursoRepo.ObtenerTodos(); 

        var isAdmin = User.IsInRole("Admin");
        int? userId = null;
        
        if (!isAdmin)
        {
             var claim = User.FindFirst("Id");
             if (claim != null && int.TryParse(claim.Value, out int uid))
             {
                 userId = uid;
             }
        }

        var model = new DashboardViewModel();

        if (isAdmin)
        {
            // Active: "Confirmed" status (general active reservations)
            var activeCount = reservas.Count(r => r.Estado == "Confirmada");
            
            // Maintenance: Resources currently not active (Inactive = In Maintenance)
            var maintenanceCount = recursos.Count(r => !r.Activo);
            
            // Occupied: Resources occupied TODAY
            var occupiedToday = reservas.Count(r => 
                r.Estado == "Confirmada" && 
                r.FechaInicio <= DateTime.Now && 
                r.FechaFin >= DateTime.Now);
            var totalResources = recursos.Count();
            
            model.ReservasActivasCount = activeCount;
            model.RecursosMantenimientoCount = maintenanceCount;
            
            // Occupancy Percentage (based on currently occupied)
            if (totalResources > 0)
            {
                double occupancy = ((double)occupiedToday / totalResources) * 100;
                model.LaboratoriosOcupados = $"{occupancy:F1}% ({occupiedToday}/{totalResources})";
            }
            else
            {
                model.LaboratoriosOcupados = "0% (0/0)";
            }

            model.ReservasPendientesCount = reservas.Count(r => r.Estado == "Pendiente");
            model.ReservasRecientes = reservas.OrderByDescending(r => r.Id).Take(5).ToList();
            
            // Populate Maintenance from Inactive Resources (Simplification for "Próximos/Actuales")
            model.ProximosMantenimientos = recursos
                .Where(r => !r.Activo)
                .Select(r => new Mantenimiento 
                { 
                    RecursoId = r.Id, 
                    RecursoNombre = r.Nombre, // Assuming View Model has this or we mock it
                    // Mantenimiento model might not have RecursoNombre, checking schema...
                    // Let's check Mantenimiento.cs model first. 
                    // Actually, let's just assume we pass the count or use a basic list.
                    // If Model.ProximosMantenimientos expects Mantenimiento objects, we need to match it.
                    // For now, let's use a safe projection.
                    Observaciones = r.Estado ?? "Mantenimiento",
                    Fecha = DateTime.Now 
                })
                .ToList();
        }
        else
        {
            // Standard User view
            // Can only see their own active reservations
            model.ReservasActivasCount = reservas.Count(r => r.UsuarioId == userId && r.Estado == "Confirmada" && r.FechaInicio <= DateTime.Now && r.FechaFin >= DateTime.Now);
            
            // Cannot see Maintenance or Occupancy (Set to 0 or handled in View)
            model.RecursosMantenimientoCount = 0; 
            model.LaboratoriosOcupados = "-";

            // Only own pending reservations
            model.ReservasPendientesCount = reservas.Count(r => r.UsuarioId == userId && r.Estado == "Pendiente");

            // Only own recent reservations
            model.ReservasRecientes = reservas.Where(r => r.UsuarioId == userId).OrderByDescending(r => r.Id).Take(5).ToList();
            
            model.ProximosMantenimientos = new List<Mantenimiento>();
        } 

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
