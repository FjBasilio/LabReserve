using Dapper;
using LabReserve.Models;
using LabReserve.Data;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LabReserve.Repositories;

public class UsuarioRepository
{
    private readonly IConfiguration _config;

    public UsuarioRepository(IConfiguration config)
    {
        _config = config;
    }

    public Usuario? ObtenerPorCorreo(string correo)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.QuerySingleOrDefault<Usuario>(
            "sp_Usuarios_ObtenerPorCorreo", 
            new { Correo = correo }, 
            commandType: CommandType.StoredProcedure);
    }

    public void Crear(Usuario usuario)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Usuarios_Crear", 
            new { usuario.Nombre, usuario.Correo, usuario.PasswordHash, usuario.Rol }, 
            commandType: CommandType.StoredProcedure);
    }

    public IEnumerable<Usuario> ObtenerTodos()
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query<Usuario>(
            "sp_Usuarios_ObtenerTodos", 
            commandType: CommandType.StoredProcedure);
    }

    public Usuario? ObtenerPorId(int id)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.QuerySingleOrDefault<Usuario>(
            "sp_Usuarios_ObtenerPorId", 
            new { Id = id }, 
            commandType: CommandType.StoredProcedure);
    }

    public void Actualizar(Usuario usuario)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Usuarios_Actualizar", 
            new { usuario.Id, usuario.Nombre, usuario.Correo, usuario.PasswordHash, usuario.Rol }, 
            commandType: CommandType.StoredProcedure);
    }

    public void CambiarPassword(int id, string passwordHash)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute("sp_Usuarios_CambiarPassword", new { Id = id, PasswordHash = passwordHash }, commandType: CommandType.StoredProcedure);
    }

    public void Eliminar(int id)
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        conn.Execute(
            "sp_Usuarios_Eliminar", 
            new { Id = id }, 
            commandType: CommandType.StoredProcedure);
    }
}
