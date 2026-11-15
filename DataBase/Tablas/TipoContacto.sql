USE MIGASOFT;
GO

CREATE TABLE TipoContacto
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_TipoContacto_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoContacto_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoContacto_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoContacto PRIMARY KEY (Id),

	CONSTRAINT CK_TipoContacto_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_TipoContacto_Descripcion
ON TipoContacto(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM TipoContacto)
BEGIN
	INSERT INTO TipoContacto (Descripcion, Activo, CreateUserId)
	VALUES
		('Email',          1, @AuditUserId),
		('Telefono Fijo',  1, @AuditUserId),
		('Celular',        1, @AuditUserId),
		('WhatsApp',       1, @AuditUserId),
		('Web',            1, @AuditUserId);
END