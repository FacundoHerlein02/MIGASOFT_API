USE MIGASOFT;
GO

CREATE TABLE TipoDireccion
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_TipoDireccion_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoDireccion_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoDireccion_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoDireccion PRIMARY KEY (Id),

	CONSTRAINT FK_TipoDireccion_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoDireccion_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoDireccion_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TipoDireccion_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_TipoDireccion_Descripcion
ON TipoDireccion(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM TipoDireccion)
BEGIN
	INSERT INTO TipoDireccion (Descripcion, Activo, CreateUserId)
	VALUES
		('Domicilio Fiscal',     1, @AuditUserId),
		('Domicilio Comercial',  1, @AuditUserId),
		('Domicilio de Entrega', 1, @AuditUserId),
		('Deposito',             1, @AuditUserId);
END
