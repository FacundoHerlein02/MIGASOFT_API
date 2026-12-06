USE MIGASOFT;
GO

CREATE TABLE ClienteDireccion
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteId INT NOT NULL,
	TipoDireccionId INT NOT NULL,
	Calle VARCHAR(120) NOT NULL,
	Numero VARCHAR(10) NOT NULL,
	Piso VARCHAR(5) NULL,
	Depto VARCHAR(5) NULL,
	Torre VARCHAR(10) NULL,
	Sector VARCHAR(10) NULL,
	Manzana VARCHAR(10) NULL,
	CodigoPostal VARCHAR(10) NOT NULL,
	LocalidadId INT NOT NULL,
	Observaciones VARCHAR(200) NULL,
	EsPrincipal BIT NOT NULL CONSTRAINT DF_ClienteDireccion_EsPrincipal DEFAULT 0,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteDireccion_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_ClienteDireccion_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_ClienteDireccion PRIMARY KEY (Id),

	CONSTRAINT FK_ClienteDireccion_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteDireccion_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteDireccion_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteDireccion_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
	CONSTRAINT FK_ClienteDireccion_TipoDireccion
	FOREIGN KEY (TipoDireccionId) REFERENCES TipoDireccion(Id),
	CONSTRAINT FK_ClienteDireccion_Localidad
	FOREIGN KEY (LocalidadId) REFERENCES Localidad(Id),

	/* Numero es VARCHAR a proposito: "S/N", "1200 bis", "KM 12". */
	CONSTRAINT CK_ClienteDireccion_Calle
	CHECK (LEN(LTRIM(RTRIM(Calle))) > 0),
	CONSTRAINT CK_ClienteDireccion_Numero
	CHECK (LEN(LTRIM(RTRIM(Numero))) > 0),
	CONSTRAINT CK_ClienteDireccion_CodigoPostal
	CHECK (LEN(LTRIM(RTRIM(CodigoPostal))) > 0)
)

/* Una sola direccion principal por cliente (p. ej. la fiscal, donde vive);
   las demas son secundarias: entregas o respaldo.
   EsPrincipal esta en la clave a proposito (dentro del filtro siempre vale 1): un indice unico solo sobre
   ClienteId hace que el scaffold de EF interprete la relacion Cliente-Direccion como 1 a 1. */
CREATE UNIQUE INDEX UX_ClienteDireccion_Principal
ON ClienteDireccion(ClienteId, EsPrincipal)
WHERE EsPrincipal = 1 AND IsDeleted = 0;

CREATE INDEX IX_ClienteDireccion_ClienteId
ON ClienteDireccion(ClienteId)
INCLUDE (TipoDireccionId, Calle, Numero, LocalidadId, EsPrincipal)
WHERE IsDeleted = 0;

/* Reportes por zona / hoja de ruta. */
CREATE INDEX IX_ClienteDireccion_LocalidadId
ON ClienteDireccion(LocalidadId)
WHERE IsDeleted = 0;

CREATE INDEX IX_ClienteDireccion_TipoDireccionId
ON ClienteDireccion(TipoDireccionId);