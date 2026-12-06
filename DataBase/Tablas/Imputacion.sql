USE MIGASOFT;
GO

CREATE TABLE Imputacion
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* La cuota que se cancela. El comprobante duenio de la deuda se obtiene
	   desde ComprobanteVencimiento.ComprobanteId: no se duplica. */
	ComprobanteVencimientoId INT NOT NULL,
	/* El documento que cancela: recibo o nota de credito de cuenta corriente. */
	ComprobanteOrigenId INT NOT NULL,
	FechaImputacion DATE NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	Observaciones VARCHAR(200) NULL,
	/* La imputacion tampoco se borra: se anula, y la cuota vuelve a quedar libre. */
	Anulado BIT NOT NULL CONSTRAINT DF_Imputacion_Anulado DEFAULT 0,
	MotivoAnulacion VARCHAR(200) NULL,
	AnuladoUserId INT NULL,
	AnuladoDateUtc DATETIME2(3) NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Imputacion_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_Imputacion PRIMARY KEY (Id),

	CONSTRAINT FK_Imputacion_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Imputacion_AnuladoUser
	FOREIGN KEY (AnuladoUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Imputacion_ComprobanteVencimiento
	FOREIGN KEY (ComprobanteVencimientoId) REFERENCES ComprobanteVencimiento(Id),
	CONSTRAINT FK_Imputacion_ComprobanteOrigen
	FOREIGN KEY (ComprobanteOrigenId) REFERENCES Comprobante(Id),

	CONSTRAINT CK_Imputacion_Importe
	CHECK (Importe > 0),

	CONSTRAINT CK_Imputacion_Anulado
	CHECK (
		   (Anulado = 0 AND MotivoAnulacion IS NULL
		               AND AnuladoUserId IS NULL AND AnuladoDateUtc IS NULL)
		OR (Anulado = 1 AND MotivoAnulacion IS NOT NULL
		               AND LEN(LTRIM(RTRIM(MotivoAnulacion))) > 0
		               AND AnuladoUserId IS NOT NULL AND AnuladoDateUtc IS NOT NULL)
	)
)

/* Un documento origen no cancela dos veces la misma cuota.
   La imputacion anulada no ocupa el lugar: se puede volver a imputar. */
CREATE UNIQUE INDEX UX_Imputacion_Cuota
ON Imputacion(ComprobanteVencimientoId, ComprobanteOrigenId)
WHERE Anulado = 0;

/* Saldo usado de un recibo o de una nota de credito. */
CREATE INDEX IX_Imputacion_ComprobanteOrigenId
ON Imputacion(ComprobanteOrigenId)
WHERE Anulado = 0;