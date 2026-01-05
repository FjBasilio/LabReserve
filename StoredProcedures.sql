CREATE OR ALTER PROCEDURE sp_Usuarios_ObtenerTodos
AS
BEGIN
    SELECT * FROM Usuarios;
END
GO

-- Schema Update for Phase 18 and Phase 22 (Folio)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Recursos' AND COLUMN_NAME = 'HorarioApertura')
BEGIN
    ALTER TABLE Recursos ADD HorarioApertura TIME NULL;
    ALTER TABLE Recursos ADD HorarioCierre TIME NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Reservas' AND COLUMN_NAME = 'Folio')
BEGIN
    ALTER TABLE Reservas ADD Folio NVARCHAR(50) NULL;
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_ObtenerPorId
    @Id INT
AS
BEGIN
    SELECT * FROM Usuarios WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_ObtenerPorCorreo
    @Correo NVARCHAR(100)
AS
BEGIN
    SELECT * FROM Usuarios WHERE Correo = @Correo;
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_Crear
    @Nombre NVARCHAR(100),
    @Correo NVARCHAR(100),
    @PasswordHash NVARCHAR(255),
    @Rol NVARCHAR(20)
AS
BEGIN
    INSERT INTO Usuarios (Nombre, Correo, PasswordHash, Rol)
    VALUES (@Nombre, @Correo, @PasswordHash, @Rol);
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_Actualizar
    @Id INT,
    @Nombre NVARCHAR(100),
    @Correo NVARCHAR(100),
    @PasswordHash NVARCHAR(255),
    @Rol NVARCHAR(20)
AS
BEGIN
    UPDATE Usuarios 
    SET Nombre = @Nombre, 
        Correo = @Correo, 
        PasswordHash = @PasswordHash, 
        Rol = @Rol 
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_Eliminar
    @Id INT
AS
BEGIN
    DELETE FROM Usuarios WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Recursos_ObtenerTodos
AS
BEGIN
    SELECT * FROM Recursos;
END
GO

CREATE OR ALTER PROCEDURE sp_Recursos_ObtenerPorId
    @Id INT
AS
BEGIN
    SELECT * FROM Recursos WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Recursos_Crear
    @Nombre NVARCHAR(100),
    @Tipo NVARCHAR(50),
    @Capacidad INT,
    @Ubicacion NVARCHAR(200),
    @Estado NVARCHAR(50),
    @Descripcion NVARCHAR(500),
    @Activo BIT,
    @HorarioApertura TIME = NULL,
    @HorarioCierre TIME = NULL
AS
BEGIN
    INSERT INTO Recursos (Nombre, Tipo, Capacidad, Ubicacion, Estado, Descripcion, Activo, HorarioApertura, HorarioCierre)
    VALUES (@Nombre, @Tipo, @Capacidad, @Ubicacion, @Estado, @Descripcion, @Activo, @HorarioApertura, @HorarioCierre);
END
GO

CREATE OR ALTER PROCEDURE sp_Recursos_Actualizar
    @Id INT,
    @Nombre NVARCHAR(100),
    @Tipo NVARCHAR(50),
    @Capacidad INT,
    @Ubicacion NVARCHAR(200),
    @Estado NVARCHAR(50),
    @Descripcion NVARCHAR(500),
    @Activo BIT,
    @HorarioApertura TIME = NULL,
    @HorarioCierre TIME = NULL
AS
BEGIN
    UPDATE Recursos
    SET Nombre = @Nombre, 
        Tipo = @Tipo, 
        Capacidad = @Capacidad, 
        Ubicacion = @Ubicacion, 
        Estado = @Estado, 
        Descripcion = @Descripcion, 
        Activo = @Activo,
        HorarioApertura = @HorarioApertura,
        HorarioCierre = @HorarioCierre
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Recursos_Eliminar
    @Id INT
AS
BEGIN
    DELETE FROM Recursos WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_ObtenerPorUsuario
    @UsuarioId INT
AS
BEGIN
    SELECT r.*, rec.Nombre as RecursoNombre 
    FROM Reservas r
    JOIN Recursos rec ON r.RecursoId = rec.Id
    WHERE r.UsuarioId = @UsuarioId
    ORDER BY r.FechaInicio DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_VerificarDisponibilidad
    @RecursoId INT,
    @FechaInicio DATETIME,
    @FechaFin DATETIME
AS
BEGIN
    -- Check 1: Resource must be Active
    IF EXISTS (SELECT 1 FROM Recursos WHERE Id = @RecursoId AND Activo = 0)
    BEGIN
        -- Return count > 0 to indicate "Unavailable" (conceptually collision with maintenance)
        SELECT 1;
        RETURN;
    END

    -- Check 2: Collision with existing Confirmada reservations
    -- Rule: 5 minute grace period. 
    -- New reservation [Start, End] overlaps if:
    -- (Start < ExistingEnd + 5min) AND (End + 5min > ExistingStart)
    SELECT COUNT(*) 
    FROM Reservas 
    WHERE RecursoId = @RecursoId 
      AND Estado = 'Confirmada'
      AND (@FechaInicio < DATEADD(minute, 5, FechaFin) 
           AND DATEADD(minute, 5, @FechaFin) > FechaInicio);
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_Crear
    @UsuarioId INT,
    @RecursoId INT,
    @FechaInicio DATETIME,
    @FechaFin DATETIME,
    @Estado NVARCHAR(20),
    @Folio NVARCHAR(50) = NULL
AS
BEGIN
    INSERT INTO Reservas (UsuarioId, RecursoId, FechaInicio, FechaFin, Estado, Folio)
    VALUES (@UsuarioId, @RecursoId, @FechaInicio, @FechaFin, @Estado, @Folio);
END
GO

CREATE OR ALTER PROCEDURE sp_Reportes_ReservasPorRecurso
AS
BEGIN
    SELECT rec.Nombre AS Recurso, COUNT(r.Id) AS Cantidad
    FROM Recursos rec
    LEFT JOIN Reservas r ON rec.Id = r.RecursoId
    GROUP BY rec.Nombre
    ORDER BY Cantidad DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_ObtenerPorRango
    @FechaInicio DATETIME,
    @FechaFin DATETIME
AS
BEGIN
    SELECT r.Id, r.FechaInicio, r.FechaFin, rec.Nombre as RecursoNombre, u.Nombre as UsuarioNombre
    FROM Reservas r
    JOIN Recursos rec ON r.RecursoId = rec.Id
    JOIN Usuarios u ON r.UsuarioId = u.Id
    WHERE (r.FechaInicio >= @FechaInicio AND r.FechaInicio < @FechaFin)
       OR (r.FechaFin > @FechaInicio AND r.FechaFin <= @FechaFin)
       OR (r.FechaInicio <= @FechaInicio AND r.FechaFin >= @FechaFin)
    ORDER BY r.FechaInicio;
END
GO

CREATE OR ALTER PROCEDURE sp_Usuarios_CambiarPassword
    @Id INT,
    @PasswordHash NVARCHAR(255)
AS
BEGIN
    UPDATE Usuarios
    SET PasswordHash = @PasswordHash
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_Cancelar
    @Id INT,
    @Motivo NVARCHAR(500)
AS
BEGIN
    UPDATE Reservas 
    SET Estado = 'Cancelada', 
        MotivoCancelacion = @Motivo
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_ObtenerTodas
AS
BEGIN
    SELECT r.*, rec.Nombre as RecursoNombre, u.Nombre as UsuarioNombre, u.Rol as UsuarioRol
    FROM Reservas r
    JOIN Recursos rec ON r.RecursoId = rec.Id
    JOIN Usuarios u ON r.UsuarioId = u.Id
    ORDER BY r.FechaInicio DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_Mantenimiento_Registrar
    @RecursoId INT,
    @EstadoAnterior NVARCHAR(50),
    @EstadoNuevo NVARCHAR(50),
    @Observaciones NVARCHAR(500)
AS
BEGIN
    -- Insert history
    INSERT INTO HistorialMantenimiento (RecursoId, Fecha, EstadoAnterior, EstadoNuevo, Observaciones)
    VALUES (@RecursoId, GETDATE(), @EstadoAnterior, @EstadoNuevo, @Observaciones);

    -- Update Resource status (Set Activo = 0 for maintenance)
    UPDATE Recursos
    SET Activo = 0,
        Estado = @EstadoNuevo
    WHERE Id = @RecursoId;
END
GO

CREATE OR ALTER PROCEDURE sp_Mantenimiento_ObtenerPorRecurso
    @RecursoId INT
AS
BEGIN
    SELECT * FROM HistorialMantenimiento 
    WHERE RecursoId = @RecursoId
    ORDER BY Fecha DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_Reservas_ObtenerPorId
    @Id INT
AS
BEGIN
    SELECT r.*, rec.Nombre as RecursoNombre, u.Nombre as UsuarioNombre, u.Rol as UsuarioRol
    FROM Reservas r
    JOIN Recursos rec ON r.RecursoId = rec.Id
    JOIN Usuarios u ON r.UsuarioId = u.Id
    WHERE r.Id = @Id;
END
GO
