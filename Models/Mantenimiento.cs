namespace LabReserve.Models;

public class Mantenimiento
{
    public int Id { get; set; }
    public int RecursoId { get; set; }
    public DateTime Fecha { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public string? Observaciones { get; set; }

    // Navigation property (optional for dapper but helpful)
    public string? RecursoNombre { get; set; }
}
