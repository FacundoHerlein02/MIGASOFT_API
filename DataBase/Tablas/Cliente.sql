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
	/* 1 = cliente fijo para vender a quien no da sus datos. Puede haber varios, y cada sucursal dice cual usa
	   (Sucursal.ClienteConsumidorFinalId). Su CUIT, el de la empresa, es solo interno: a ARCA se informa
	   sin identificar, porque rechaza un receptor con el documento del emisor. */
	EsConsumidorFinal BIT NOT NULL CONSTRAINT DF_Cliente_EsConsumidorFinal DEFAULT 0,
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

/* Los consumidores finales pueden repetir el CUIT entre ellos: todos llevan el de la empresa. Que no
   repitan el de un cliente comun lo valida el caso de uso: un indice filtrado no compara los dos grupos. */
CREATE UNIQUE INDEX UX_Cliente_CUIT
ON Cliente(CUIT)
WHERE IsDeleted = 0 AND EsConsumidorFinal = 0;

CREATE INDEX IX_Cliente_CategoriaIVAId
ON Cliente(CategoriaIVAId)
INCLUDE (RazonSocial, CUIT)
WHERE IsDeleted = 0;