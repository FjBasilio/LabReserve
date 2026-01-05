namespace LabReserve.Models;

public class Reserva
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int RecursoId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = "Confirmada";
    public string? MotivoCancelacion { get; set; }
    public string? Folio { get; set; }

    // ViewModel helpers (not in table but helps with dapper mapping if needed)
    public string? RecursoNombre { get; set; }
    public string? UsuarioNombre { get; set; }
    public string? UsuarioRol { get; set; }
}
