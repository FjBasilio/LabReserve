using Dapper;
using LabReserve.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LabReserve.Repositories;

public class PersonaRepository
{
    private readonly IConfiguration _config;

    public PersonaRepository(IConfiguration config)
    {
        _config = config;
    }

    public IEnumerable<PersonaDto> Obtener()
    {
        using var conn = new SqlConnection(
            _config.GetConnectionString("DefaultConnection"));

        return conn.Query<PersonaDto>(
            "xE_spTraeListaAlumnos",
            commandType: CommandType.StoredProcedure);
    }
}
