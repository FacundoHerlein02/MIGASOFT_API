CREATE TABLE Usuario
(
	Id INT IDENTITY PRIMARY KEY NOT NULL,
	NombreUsuario VARCHAR(50) NOT NULL UNIQUE,
	Clave VARCHAR(255) NOT NULL,
    
    Nombre VARCHAR(100) NOT NULL,
    Apellido VARCHAR(100) NOT NULL,
    Email VARCHAR(150) NOT NULL UNIQUE,

    -- 2. Seguridad y Estado
    Activo BIT NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT 1, --borrado/deshabilitar
    Bloqueado BIT NOT NULL CONSTRAINT DF_Usuario_Bloqueado DEFAULT 0, --Por intentos fallidos
    IntentosFallidos INT NOT NULL CONSTRAINT DF_Usuario_Intentos DEFAULT 0,
    UltimoLogin DATETIME2(3) NULL,

	CreateUserId INT NOT NULL,
    CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_Usuario_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDate DATETIME2(3) NULL
)

--DEsarrollo futuro
CREATE TABLE ClienteCC
(
	Id INT IDENTITY PRIMARY KEY NOT NULL
)


CREATE TABLE IvaCategoria
(	
	Id INT IDENTITY PRIMARY KEY NOT NULL,
	Codigo VARCHAR(5) NOT NULL UNIQUE,
	Descripcion VARCHAR(50) NOT NULL UNIQUE,
	CreateUserId INT NOT NULL,
    CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_IVACategoria_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDate DATETIME2(3) NULL
)

CREATE TABLE IvaAlicuota
(
	Id INT IDENTITY PRIMARY KEY NOT NULL,
	Codigo VARCHAR(5) NOT NULL UNIQUE,
	Descripcion VARCHAR(50) NOT NULL,
	Porcentaje NUMERIC(5,2) NOT NULL CONSTRAINT CK_Porcentaje CHECK (Porcentaje>= 0 AND Porcentaje<=100),

	CreateUserId INT NOT NULL,
    CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_IVAAlicuota_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDate DATETIME2(3) NULL
)