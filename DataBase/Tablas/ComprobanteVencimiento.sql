USE MIGASOFT;
GO

CREATE TABLE ComprobanteVencimiento
(
	Id INT IDENTITY(1,1) NOT NULL,
	ComprobanteId INT NOT NULL,
	NumeroCuota SMALLINT NOT NULL,
	FechaVencimiento DATE NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ComprobanteVencimiento_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ComprobanteVencimiento PRIMARY KEY (Id),

	CONSTRAINT FK_ComprobanteVencimiento_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ComprobanteVencimiento_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),

	CONSTRAINT CK_ComprobanteVencimiento_NumeroCuota
	CHECK (NumeroCuota >= 1),

	CONSTRAINT CK_ComprobanteVencimiento_Importe
	CHECK (Importe > 0)
)

/* Una cuota no se repite dentro de un comprobante. */
CREATE UNIQUE INDEX UX_ComprobanteVencimiento_Comprobante_Cuota
ON ComprobanteVencimiento(ComprobanteId, NumeroCuota);

/* Agenda de cobranza: vencimientos por fecha. */
CREATE INDEX IX_ComprobanteVencimiento_FechaVencimiento
ON ComprobanteVencimiento(FechaVencimiento)
INCLUDE (ComprobanteId, Importe);