USE MIGASOFT;
GO

CREATE TABLE TipoContacto
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	/* Identificador estable que lee el codigo para validar y normalizar el valor del contacto.
	   Sin DEFAULT a proposito: todo tipo nuevo tiene que declarar su formato. */
	Formato VARCHAR(10) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_TipoContacto_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoContacto_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoContacto_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoContacto PRIMARY KEY (Id),

	CONSTRAINT FK_TipoContacto_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoContacto_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoContacto_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TipoContacto_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_TipoContacto_Formato
	CHECK (Formato IN ('EMAIL', 'TELEFONO', 'WEB', 'TEXTO'))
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
	INSERT INTO TipoContacto (Descripcion, Formato, Activo, CreateUserId)
	VALUES
		('Email',          'EMAIL',    1, @AuditUserId),
		('Telefono Fijo',  'TELEFONO', 1, @AuditUserId),
		('Celular',        'TELEFONO', 1, @AuditUserId),
		('WhatsApp',       'TELEFONO', 1, @AuditUserId),
		('Web',            'WEB',      1, @AuditUserId);
END