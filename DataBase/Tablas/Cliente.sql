USE MIGASOFT;
GO

CREATE TABLE Cliente
(
	Id INT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(10) NOT NULL,
	CUIT VARCHAR(11) NOT NULL,
	RazonSocial VARCHAR(150) NOT NULL,
	NombreFantasia VARCHAR(150) NULL,	
	CategoriaIVAId INT NOT NULL,	
	FechaNacimiento DATE NULL,
	Observaciones VARCHAR(500) NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Cliente_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Cliente_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Cliente_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,
    -- Concurrencia optimista: SQL Server la cambia sola en cada UPDATE de la fila.
    RowVersion ROWVERSION NOT NULL,
	CONSTRAINT CK_Cliente_Codigo
    CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT PK_Cliente PRIMARY KEY (Id),

	CONSTRAINT FK_Cliente_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Cliente_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Cliente_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Cliente_CategoriaIVA
    FOREIGN KEY (CategoriaIVAId) REFERENCES CategoriaIVA(Id)
)
CREATE UNIQUE INDEX UX_Cliente_Codigo
ON Cliente(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Cliente_CUIT
ON Cliente(CUIT)
WHERE IsDeleted = 0;

CREATE INDEX IX_Cliente_CategoriaIVAId
ON Cliente(CategoriaIVAId)
INCLUDE (RazonSocial, CUIT)
WHERE IsDeleted = 0;