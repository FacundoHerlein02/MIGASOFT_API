USE MIGASOFT;
GO

CREATE TABLE ChequeKardex
(
	Id INT IDENTITY(1,1) NOT NULL,
	ChequeId INT NOT NULL,
	ChequeKardexTipoMovId CHAR(1) NOT NULL,
	FechaMovimiento DATE NOT NULL,
	/* El pago que trajo el cheque a la cartera.
	   NULL en depositos, endosos, rechazos y devoluciones. */
	ComprobanteMedioPagoId INT NULL,
	/* Destino del movimiento. Uno solo por fila.
	Banco: donde se deposito o desconto. Puede no ser el banco emisor del cheque.
	Cliente: a quien se le endoso o devolvio el cheque.
	Proveedor: pendiente, no existe el maestro. */
	BancoId INT NULL,
	ClienteId INT NULL,
	/* Motivo del rechazo, numero de operacion, aclaraciones. */
	Observaciones VARCHAR(200) NULL,
	/* Append-only: el kardex no se borra ni se edita. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ChequeKardex_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ChequeKardex PRIMARY KEY (Id),

	CONSTRAINT FK_ChequeKardex_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ChequeKardex_Cheque
	FOREIGN KEY (ChequeId) REFERENCES Cheque(Id),
	CONSTRAINT FK_ChequeKardex_TipoMov
	FOREIGN KEY (ChequeKardexTipoMovId) REFERENCES ChequeKardexTipoMov(Id),
	CONSTRAINT FK_ChequeKardex_ComprobanteMedioPago
	FOREIGN KEY (ComprobanteMedioPagoId) REFERENCES ComprobanteMedioPago(Id),
	CONSTRAINT FK_ChequeKardex_Banco
	FOREIGN KEY (BancoId) REFERENCES Banco(Id),
	CONSTRAINT FK_ChequeKardex_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
		
	CONSTRAINT CK_ChequeKardex_Destino
	CHECK (
		(CASE WHEN BancoId IS NULL THEN 0 ELSE 1 END)
		+ (CASE WHEN ClienteId IS NULL THEN 0 ELSE 1 END) <= 1
	),

	/* Una baja de cartera sin motivo no se puede auditar. */
	CONSTRAINT CK_ChequeKardex_MotivoBaja
	CHECK (ChequeKardexTipoMovId <> 'X' OR ISNULL(LEN(LTRIM(RTRIM(Observaciones))), 0) > 0)
)

/* Un cheque entra a cartera una sola vez. */
CREATE UNIQUE INDEX UX_ChequeKardex_Ingreso
ON ChequeKardex(ChequeId)
WHERE ChequeKardexTipoMovId = 'I';

/* Estado y custodia de un cheque: se lee su historial por orden de carga. */
CREATE INDEX IX_ChequeKardex_ChequeId
ON ChequeKardex(ChequeId)
INCLUDE (ChequeKardexTipoMovId, FechaMovimiento);

/* Trazabilidad del pago que origino el ingreso. */
CREATE INDEX IX_ChequeKardex_ComprobanteMedioPagoId
ON ChequeKardex(ComprobanteMedioPagoId)
WHERE ComprobanteMedioPagoId IS NOT NULL;

/* Depositos y descuentos por banco. */
CREATE INDEX IX_ChequeKardex_BancoId
ON ChequeKardex(BancoId)
WHERE BancoId IS NOT NULL;

/* Endosos y devoluciones por cliente. */
CREATE INDEX IX_ChequeKardex_ClienteId
ON ChequeKardex(ClienteId)
WHERE ClienteId IS NOT NULL;

