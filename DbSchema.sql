IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Usuarios')
BEGIN
    CREATE TABLE Usuarios (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Nombre NVARCHAR(100) NOT NULL,
        Correo NVARCHAR(100) UNIQUE NOT NULL,
        PasswordHash NVARCHAR(255) NOT NULL,
        Rol NVARCHAR(20) NOT NULL -- 'Admin', 'Standard'
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Recursos')
BEGIN
    CREATE TABLE Recursos (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Nombre NVARCHAR(100) NOT NULL,
        Tipo NVARCHAR(50) NOT NULL,
        Capacidad INT NOT NULL,
        Ubicacion NVARCHAR(200),
        Estado NVARCHAR(50) NOT NULL DEFAULT 'Funcional',
        Descripcion NVARCHAR(500),
        Activo BIT NOT NULL DEFAULT 1
    );
END
ELSE
BEGIN
    -- Ensure columns exist for existing tables
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Recursos') AND name = 'Ubicacion')
    BEGIN
        ALTER TABLE Recursos ADD Ubicacion NVARCHAR(200);
    END
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Recursos') AND name = 'Estado')
    BEGIN
        ALTER TABLE Recursos ADD Estado NVARCHAR(50) NOT NULL DEFAULT 'Funcional';
    END
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'HistorialMantenimiento')
BEGIN
    CREATE TABLE HistorialMantenimiento (
        Id INT PRIMARY KEY IDENTITY(1,1),
        RecursoId INT NOT NULL,
        Fecha DATETIME NOT NULL DEFAULT GETDATE(),
        EstadoAnterior NVARCHAR(50),
        EstadoNuevo NVARCHAR(50) NOT NULL,
        Observaciones NVARCHAR(500),
        CONSTRAINT FK_Historial_Recursos FOREIGN KEY (RecursoId) REFERENCES Recursos(Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Reservas')
BEGIN
    CREATE TABLE Reservas (
        Id INT PRIMARY KEY IDENTITY(1,1),
        UsuarioId INT NOT NULL,
        RecursoId INT NOT NULL,
        FechaInicio DATETIME NOT NULL,
        FechaFin DATETIME NOT NULL,
        Estado NVARCHAR(20) NOT NULL, -- 'Confirmada', 'Cancelada'
        CONSTRAINT FK_Reservas_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id),
        CONSTRAINT FK_Reservas_Recursos FOREIGN KEY (RecursoId) REFERENCES Recursos(Id)
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Reservas') AND name = 'MotivoCancelacion')
    BEGIN
        ALTER TABLE Reservas ADD MotivoCancelacion NVARCHAR(500);
    END
END
GO
