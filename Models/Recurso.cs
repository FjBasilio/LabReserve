namespace LabReserve.Models;

public class Recurso
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty; // Laboratorio, Equipo de Cómputo, Proyector
    public int Capacidad { get; set; }
    public string? Ubicacion { get; set; }
    public string Estado { get; set; } = "Funcional"; // Funcional, Fuera de Servicio, Mantenimiento
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public TimeSpan? HorarioApertura { get; set; }
    public TimeSpan? HorarioCierre { get; set; }
}
