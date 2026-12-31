USE MIGASOFT;
GO

/* Que tipo de venta es: define el precio y si genera deuda. Catalogo de sistema: el codigo depende de estos valores,
   asi que se cargan solo por script. Lo unico que se edita desde la API es el descuento.
   Cuando vence cada cuota lo dice solo PlanFinanciacion. */
CREATE TABLE CondicionVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Codigo estable para la aplicacion. La descripcion puede cambiar, el codigo no. */
	Codigo VARCHAR(20) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	/* Descuento sobre el precio de lista. 15.00 = 15% menos. El importe se congela en cada comprobante. */
	DescuentoPorcentaje DECIMAL(5,2) NOT NULL CONSTRAINT DF_CondicionVenta_DescuentoPorcentaje DEFAULT 0,
	/* Si es 1, la venta genera vencimientos e imputaciones. */
	RequiereCuentaCorriente BIT NOT NULL CONSTRAINT DF_CondicionVenta_RequiereCuentaCorriente DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_CondicionVenta_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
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

	CONSTRAINT CK_CondicionVenta_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_CondicionVenta_DescuentoPorcentaje
	CHECK (DescuentoPorcentaje >= 0 AND DescuentoPorcentaje < 100)
)

CREATE UNIQUE INDEX UX_CondicionVenta_Codigo
ON CondicionVenta(Codigo)
WHERE IsDeleted = 0;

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
	INSERT INTO CondicionVenta (Codigo, Descripcion, DescuentoPorcentaje, RequiereCuentaCorriente, Activo, CreateUserId)
	VALUES
		/* Todo en un pago: efectivo, transferencia, debito o credito en un pago. */
		('CONTADO',          'Contado',            0, 0, 1, @AuditUserId),
		/* Cuotas propias, segun el plan. */
		('CUENTA_CORRIENTE', 'Cuenta Corriente',   0, 1, 1, @AuditUserId),
		/* Cuotas con tarjeta, solas o combinadas con un pago. */
		('TARJETA',          'Tarjeta de Credito', 0, 0, 1, @AuditUserId);
END