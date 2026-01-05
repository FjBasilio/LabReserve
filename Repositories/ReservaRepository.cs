using Dapper;
using LabReserve.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;

namespace LabReserve.Repositories;

public class ReservaRepository
{
    private readonly IConfiguration _config;

    public ReservaRepository(IConfiguration config)
    {
        _config = config;
    }

    public IEnumerable<Reserva> ObtenerPorUsuario(int usuarioId)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Reserva>("sp_Reservas_ObtenerPorUsuario", 
            new { UsuarioId = usuarioId }, 
            commandType: CommandType.StoredProcedure);
    }

    public bool VerificarDisponibilidad(int recursoId, DateTime inicio, DateTime fin)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        var count = conn.ExecuteScalar<int>("sp_Reservas_VerificarDisponibilidad", 
            new { RecursoId = recursoId, FechaInicio = inicio, FechaFin = fin }, 
            commandType: CommandType.StoredProcedure);
        return count == 0;
    }

    public void Crear(Reserva reserva)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute("sp_Reservas_Crear", 
            new { reserva.UsuarioId, reserva.RecursoId, reserva.FechaInicio, reserva.FechaFin, reserva.Estado, reserva.Folio }, 
            commandType: CommandType.StoredProcedure);
    }

    public IEnumerable<Reserva> ObtenerPorRango(DateTime inicio, DateTime fin)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Reserva>("sp_Reservas_ObtenerPorRango", 
            new { FechaInicio = inicio, FechaFin = fin }, 
            commandType: CommandType.StoredProcedure);
    }

    public void Cancelar(int id, string motivo)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute("sp_Reservas_Cancelar", new { Id = id, Motivo = motivo }, commandType: CommandType.StoredProcedure);
    }

    public IEnumerable<Reserva> ObtenerTodas()
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Reserva>("sp_Reservas_ObtenerTodas", commandType: CommandType.StoredProcedure);
    }
    public Reserva? ObtenerPorId(int id)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.QuerySingleOrDefault<Reserva>("sp_Reservas_ObtenerPorId", new { Id = id }, commandType: CommandType.StoredProcedure);
    }

    public void ActualizarEstado(int id, string estado)
    {
         using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
         // Assuming we can use a direct query or need a new SP. 
         // For expediency, using direct SQL or reusing an SP if flexible. 
         // Better to create SP, but let's use inline for MVP if acceptable, else create SP.
         // Let's create 'sp_Reservas_ActualizarEstado' in next step or use Update SP.
         conn.Execute("UPDATE Reservas SET Estado = @Estado WHERE Id = @Id", new { Id = id, Estado = estado });
    }
}
