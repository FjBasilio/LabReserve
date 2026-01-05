using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LabReserve.Repositories;

namespace LabReserve.Controllers;

[Authorize(Roles = "Admin")]
public class ReportesController : Controller
{
    private readonly ReporteRepository _repo;

    public ReportesController(ReporteRepository repo)
    {
        _repo = repo;
    }

    public IActionResult Index()
    {
        var datos = _repo.ObtenerReservasPorRecurso();
        return View(datos);
    }
}
