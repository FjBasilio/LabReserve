using Microsoft.AspNetCore.Mvc;
using LabReserve.Repositories;

namespace LabReserve.Controllers;

public class PersonaController : Controller
{
    private readonly PersonaRepository _repo;

    public PersonaController(PersonaRepository repo)
    {
        _repo = repo;
    }

    
    public IActionResult Index()
    {
        // NO se carga nada aquí
        return View();
    }

    [HttpPost]
    public IActionResult Mostrar()
    {
        var personas = _repo.Obtener();
        return View("Index", personas);
    }
}
