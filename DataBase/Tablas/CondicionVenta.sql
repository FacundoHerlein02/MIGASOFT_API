USE MIGASOFT;
GO

CREATE TABLE CondicionVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	/* Dias hasta el primer vencimiento cuando la venta no tiene plan de financiacion. */
	DiasVencimiento SMALLINT NOT NULL CONSTRAINT DF_CondicionVenta_DiasVencimiento DEFAULT 0,
	/* Si es 1, la venta genera vencimientos e imputaciones. */
	RequiereCuentaCorriente BIT NOT NULL CONSTRAINT DF_CondicionVenta_RequiereCuentaCorriente DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_CondicionVenta_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_CondicionVenta_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_CondicionVenta_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_CondicionVenta PRIMARY KEY (Id),

	CONSTRAINT FK_CondicionVenta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_CondicionVenta_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_CondicionVenta_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_CondicionVenta_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_CondicionVenta_DiasVencimiento
	CHECK (DiasVencimiento >= 0)
)

CREATE UNIQUE INDEX UX_CondicionVenta_Descripcion
ON CondicionVenta(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM CondicionVenta)
BEGIN
	INSERT INTO CondicionVenta (Descripcion, DiasVencimiento, RequiereCuentaCorriente, Activo, CreateUserId)
	VALUES
		('Contado',            0,  0, 1, @AuditUserId),
		('Cuenta Corriente',   30, 1, 1, @AuditUserId),
		('Tarjeta de Credito', 0,  0, 1, @AuditUserId);

		--('Tarjeta de Debito',  0,  0, 1, @AuditUserId),
		--('Transferencia',      0,  0, 1, @AuditUserId),
		--('Cheque',             30, 0, 1, @AuditUserId);
END