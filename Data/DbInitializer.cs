using Dapper;
using Microsoft.Data.SqlClient;

namespace LabReserve.Data;

public class DbInitializer
{
    private readonly IConfiguration _configuration;

    public DbInitializer(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void Initialize()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        ExecuteSqlScript(connection, "DbSchema.sql");
        ExecuteSqlScript(connection, "StoredProcedures.sql");

        // Seed Admin User
        var userCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Usuarios");
        if (userCount == 0)
        {
            var adminUser = new LabReserve.Models.Usuario
            {
                Nombre = "Administrador",
                Correo = "admin@lab.com",
                PasswordHash = SecurityHelper.HashPassword("admin123"), 
                Rol = "Admin"
            };

            var repo = new LabReserve.Repositories.UsuarioRepository(_configuration);
            repo.Crear(adminUser);
        }
    }

    private void ExecuteSqlScript(SqlConnection connection, string fileName)
    {
        var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
        if (!File.Exists(scriptPath)) 
        {
            scriptPath = fileName; // Fallback to current directory (project root in dev)
        }

        if (File.Exists(scriptPath))
        {
            var script = File.ReadAllText(scriptPath);
            // Robust Split by GO (case-insensitive, handles various line endings)
            var commands = System.Text.RegularExpressions.Regex.Split(
                script, 
                @"^\s*GO\s*$", 
                System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            foreach (var cmd in commands)
            {
                if (!string.IsNullOrWhiteSpace(cmd))
                {
                    try 
                    { 
                        connection.Execute(cmd); 
                    }
                    catch (Exception ex) 
                    { 
                        // Log but continue for idempotent scripts if needed, 
                        // though here we might want to know if a PROC fails.
                        Console.WriteLine($"Error executing command in {fileName}: {ex.Message}");
                    }
                }
            }
        }
    }
}
