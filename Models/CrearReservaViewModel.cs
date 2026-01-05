using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace LabReserve.Models;

public class CrearReservaViewModel
{
    [Required]
    public int RecursoId { get; set; }
    
    [Required]
    [DataType(DataType.Date)]
    public DateTime Fecha { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Time)]
    public TimeSpan HoraInicio { get; set; } = new TimeSpan(9, 0, 0);

    [Required]
    [DataType(DataType.Time)]
    public TimeSpan HoraFin { get; set; } = new TimeSpan(10, 0, 0);

    public SelectList? Recursos { get; set; }
}
