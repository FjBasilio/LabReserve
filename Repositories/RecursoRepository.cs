using Dapper;
using LabReserve.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LabReserve.Repositories;

public class RecursoRepository
{
    private readonly IConfiguration _config;

    public RecursoRepository(IConfiguration config)
    {
        _config = config;
    }

    public IEnumerable<Recurso> ObtenerTodos()
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Recurso>(
            "sp_Recursos_ObtenerTodos", 
            commandType: CommandType.StoredProcedure);
    }

    public Recurso? ObtenerPorId(int id)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.QuerySingleOrDefault<Recurso>(
            "sp_Recursos_ObtenerPorId", 
            new { Id = id }, 
            commandType: CommandType.StoredProcedure);
    }

    public void Crear(Recurso recurso)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Recursos_Crear", 
            new { 
                recurso.Nombre, recurso.Tipo, recurso.Capacidad, recurso.Ubicacion, 
                recurso.Estado, recurso.Descripcion, recurso.Activo,
                recurso.HorarioApertura, recurso.HorarioCierre
            }, 
            commandType: CommandType.StoredProcedure);
    }

    public void Actualizar(Recurso recurso)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Recursos_Actualizar", 
            new { 
                recurso.Id, recurso.Nombre, recurso.Tipo, recurso.Capacidad, recurso.Ubicacion, 
                recurso.Estado, recurso.Descripcion, recurso.Activo,
                recurso.HorarioApertura, recurso.HorarioCierre
            }, 
            commandType: CommandType.StoredProcedure);
    }

    public void RegistrarMantenimiento(int recursoId, string? estadoAnterior, string estadoNuevo, string? observaciones)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Mantenimiento_Registrar",
            new { RecursoId = recursoId, EstadoAnterior = estadoAnterior, EstadoNuevo = estadoNuevo, Observaciones = observaciones },
            commandType: CommandType.StoredProcedure);
    }

    public IEnumerable<Mantenimiento> ObtenerHistorial(int recursoId)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Mantenimiento>(
            "sp_Mantenimiento_ObtenerPorRecurso",
            new { RecursoId = recursoId },
            commandType: CommandType.StoredProcedure);
    }

    public void Eliminar(int id)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Recursos_Eliminar", 
            new { Id = id }, 
            commandType: CommandType.StoredProcedure);
    }
}
