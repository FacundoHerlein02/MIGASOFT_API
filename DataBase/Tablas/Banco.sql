USE MIGASOFT;
GO

CREATE TABLE Banco
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Codigo de entidad del BCRA. NULL = entidad no bancaria (fintech, cooperativa). */
	CodigoBCRA SMALLINT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Banco_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Banco_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Banco_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_Banco PRIMARY KEY (Id),

	CONSTRAINT FK_Banco_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Banco_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Banco_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Banco_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_Banco_CodigoBCRA
	CHECK (CodigoBCRA IS NULL OR (CodigoBCRA >= 1 AND CodigoBCRA <= 999))
)

CREATE UNIQUE INDEX UX_Banco_Descripcion
ON Banco(Descripcion)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Banco_CodigoBCRA
ON Banco(CodigoBCRA)
WHERE CodigoBCRA IS NOT NULL AND IsDeleted = 0;