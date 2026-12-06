USE MIGASOFT;
GO

CREATE TABLE TipoComprobanteGrupo
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Codigo estable para la aplicacion. El nombre puede cambiar, el codigo no. */
	Codigo VARCHAR(50) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_TipoComprobanteGrupo_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoComprobanteGrupo_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoComprobanteGrupo_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoComprobanteGrupo PRIMARY KEY (Id),

	CONSTRAINT FK_TipoComprobanteGrupo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoComprobanteGrupo_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoComprobanteGrupo_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TipoComprobanteGrupo_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_TipoComprobanteGrupo_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_TipoComprobanteGrupo_Codigo
ON TipoComprobanteGrupo(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_TipoComprobanteGrupo_Descripcion
ON TipoComprobanteGrupo(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - familias para los filtrados del ABM de comprobantes
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM TipoComprobanteGrupo)
BEGIN
	INSERT INTO TipoComprobanteGrupo (Codigo, Descripcion, Activo, CreateUserId)
	VALUES
		('FACTURAS_CLIENTES',      'Facturas Clientes',          1, @AuditUserId),
		('NOTAS_CREDITO_CLIENTES', 'Notas de Credito Clientes',  1, @AuditUserId),
		('NOTAS_DEBITO_CLIENTES',  'Notas de Debito Clientes',   1, @AuditUserId),
		('RECIBOS_CLIENTES',       'Recibos Clientes',           1, @AuditUserId),
		('REMITOS_CLIENTES',       'Remitos Clientes',           1, @AuditUserId),
		('AJUSTES_STOCK',          'Ajustes de Stock',           1, @AuditUserId),
		('TRANSFERENCIAS_STOCK',   'Transferencias de Stock',    1, @AuditUserId);
END