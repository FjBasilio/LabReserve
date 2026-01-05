using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;

namespace LabReserve.Repositories;

public class ReporteRepository
{
    private readonly IConfiguration _config;

    public ReporteRepository(IConfiguration config)
    {
        _config = config;
    }

    public IEnumerable<dynamic> ObtenerReservasPorRecurso()
    {
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        return conn.Query("sp_Reportes_ReservasPorRecurso", commandType: CommandType.StoredProcedure);
    }
}
