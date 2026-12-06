USE MIGASOFT;
GO

CREATE TABLE TipoMedioPago
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Codigo estable para la aplicacion. El nombre puede cambiar, el codigo no. */
	Codigo VARCHAR(30) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	/* Tarjeta: la UI pide marca y plan de financiacion. La base no lo puede validar:
	   un CHECK no cruza tablas. */
	EsTarjeta BIT NOT NULL CONSTRAINT DF_TipoMedioPago_EsTarjeta DEFAULT 0,
	/* Cheque, transferencia, tarjeta: se registra numero de referencia. Efectivo no. */
	RequiereReferencia BIT NOT NULL CONSTRAINT DF_TipoMedioPago_RequiereReferencia DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_TipoMedioPago_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoMedioPago_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoMedioPago_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoMedioPago PRIMARY KEY (Id),

	CONSTRAINT FK_TipoMedioPago_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoMedioPago_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoMedioPago_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TipoMedioPago_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_TipoMedioPago_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_TipoMedioPago_Codigo
ON TipoMedioPago(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_TipoMedioPago_Descripcion
ON TipoMedioPago(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   Sin medios de pago no se puede registrar un cobro: son datos de arranque.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM TipoMedioPago)
BEGIN
	INSERT INTO TipoMedioPago
		(Codigo, Descripcion, EsTarjeta, RequiereReferencia, Activo, CreateUserId)
	VALUES
		('EFECTIVO',        'Efectivo',            0, 0, 1, @AuditUserId),
		('CHEQUE',          'Cheque',              0, 1, 1, @AuditUserId),
		('TRANSFERENCIA',   'Transferencia',       0, 1, 1, @AuditUserId),
		('TARJETA_CREDITO', 'Tarjeta de Credito',  1, 1, 1, @AuditUserId),
		('TARJETA_DEBITO',  'Tarjeta de Debito',   1, 1, 1, @AuditUserId);
END