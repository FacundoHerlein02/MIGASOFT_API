USE MIGASOFT;
GO

/* Cuantas cuotas, con que interes y cuando vence cada una. Despues del alta solo cambian la descripcion y si esta
   activo: el pago con tarjeta guarda que plan se uso, no sus cuotas. Otro interes es otro plan. */
CREATE TABLE PlanFinanciacion
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	/* NULL = financiacion propia / cuenta corriente. NOT NULL = plan de una marca. */
	MarcaTarjetaId INT NULL,
	CantidadCuotas SMALLINT NOT NULL,
	/* Multiplicador sobre el subtotal. 1.000000 = sin interes. */
	Coeficiente DECIMAL(9,6) NOT NULL CONSTRAINT DF_PlanFinanciacion_Coeficiente DEFAULT 1,
	--cuantos meses, desde la fecha del comprobante, hasta el primer vencimiento.
	MesesPrimerVencimiento SMALLINT NOT NULL CONSTRAINT DF_PlanFinanciacion_MesesPrimerVencimiento DEFAULT 1,
	--cuantos meses entre un vencimiento y el siguiente.
	MesesEntreVencimientos SMALLINT NOT NULL CONSTRAINT DF_PlanFinanciacion_MesesEntreVencimientos DEFAULT 1,
	Activo BIT NOT NULL CONSTRAINT DF_PlanFinanciacion_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_PlanFinanciacion_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_PlanFinanciacion_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_PlanFinanciacion PRIMARY KEY (Id),

	CONSTRAINT FK_PlanFinanciacion_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PlanFinanciacion_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PlanFinanciacion_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PlanFinanciacion_MarcaTarjeta
	FOREIGN KEY (MarcaTarjetaId) REFERENCES MarcaTarjeta(Id),

	CONSTRAINT CK_PlanFinanciacion_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_PlanFinanciacion_CantidadCuotas
	CHECK (CantidadCuotas > 0),

	CONSTRAINT CK_PlanFinanciacion_Coeficiente
	CHECK (Coeficiente >= 1),

	CONSTRAINT CK_PlanFinanciacion_MesesPrimerVencimiento
	CHECK (MesesPrimerVencimiento >= 1),

	CONSTRAINT CK_PlanFinanciacion_MesesEntreVencimientos
	CHECK (MesesEntreVencimientos >= 1)
)

CREATE UNIQUE INDEX UX_PlanFinanciacion_Descripcion
ON PlanFinanciacion(Descripcion)
WHERE IsDeleted = 0;

/* Para cuenta corriente solo puede haber un plan por cantidad de cuotas:
   el usuario elige cuotas y el sistema resuelve el interes solo. */
CREATE UNIQUE INDEX UX_PlanFinanciacion_CuentaCorriente
ON PlanFinanciacion(CantidadCuotas)
WHERE MarcaTarjetaId IS NULL AND IsDeleted = 0;

CREATE INDEX IX_PlanFinanciacion_MarcaTarjetaId
ON PlanFinanciacion(MarcaTarjetaId)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   Solo el plan base sin interes: sin el, ninguna venta de cuenta corriente opera.
   Los planes con interes los carga el usuario.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM PlanFinanciacion WHERE MarcaTarjetaId IS NULL AND CantidadCuotas = 1 AND IsDeleted = 0)
BEGIN
	INSERT INTO PlanFinanciacion
		(Descripcion, MarcaTarjetaId, CantidadCuotas, Coeficiente, MesesPrimerVencimiento, MesesEntreVencimientos, Activo, CreateUserId)
	VALUES
		('Cuenta Corriente 1 cuota sin interes', NULL, 1, 1.000000, 1, 1, 1, @AuditUserId);
END