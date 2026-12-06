USE MIGASOFT;
GO

CREATE TABLE ComprobanteMedioPago
(
	Id INT IDENTITY(1,1) NOT NULL,
	ComprobanteId INT NOT NULL,
	TipoMedioPagoId INT NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	/* Solo tarjeta: marca y plan de financiacion con el que se cobro.
	   Las cuotas las define el plan, no se repiten aca. */
	MarcaTarjetaId INT NULL,
	PlanFinanciacionId INT NULL,
	/* Solo cheque: el instrumento. El numero, el banco y el importe viven en Cheque. */
	ChequeId INT NULL,
	/* Numero de cupon de tarjeta u operacion de transferencia.
	   Si el pago es con cheque, va NULL: el numero lo tiene Cheque. */
	NumeroReferencia VARCHAR(50) NULL,
	Observaciones VARCHAR(200) NULL,
	/* Parte de un comprobante: no se borra ni se edita, se revierte con nota de credito. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ComprobanteMedioPago_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ComprobanteMedioPago PRIMARY KEY (Id),

	CONSTRAINT FK_ComprobanteMedioPago_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ComprobanteMedioPago_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),
	CONSTRAINT FK_ComprobanteMedioPago_TipoMedioPago
	FOREIGN KEY (TipoMedioPagoId) REFERENCES TipoMedioPago(Id),
	CONSTRAINT FK_ComprobanteMedioPago_MarcaTarjeta
	FOREIGN KEY (MarcaTarjetaId) REFERENCES MarcaTarjeta(Id),
	CONSTRAINT FK_ComprobanteMedioPago_PlanFinanciacion
	FOREIGN KEY (PlanFinanciacionId) REFERENCES PlanFinanciacion(Id),
	CONSTRAINT FK_ComprobanteMedioPago_Cheque
	FOREIGN KEY (ChequeId) REFERENCES Cheque(Id),

	CONSTRAINT CK_ComprobanteMedioPago_Importe
	CHECK (Importe > 0),

	/* Un plan de financiacion sin marca de tarjeta no existe. */
	CONSTRAINT CK_ComprobanteMedioPago_PlanConMarca
	CHECK (PlanFinanciacionId IS NULL OR MarcaTarjetaId IS NOT NULL),

	/* Con cheque vinculado, el numero vive en Cheque.Numero. No se duplica. */
	CONSTRAINT CK_ComprobanteMedioPago_Referencia
	CHECK (ChequeId IS NULL OR NumeroReferencia IS NULL)
)

/* Soporte de la FK y de los pagos de un comprobante. */
CREATE INDEX IX_ComprobanteMedioPago_ComprobanteId
ON ComprobanteMedioPago(ComprobanteId);

/* Arqueo y reportes por medio de pago. */
CREATE INDEX IX_ComprobanteMedioPago_TipoMedioPagoId
ON ComprobanteMedioPago(TipoMedioPagoId);

/* Un cheque fisico paga un solo comprobante.
   Si un cheque cubre tres facturas, se registra un recibo y Imputacion las reparte. */
CREATE UNIQUE INDEX UX_ComprobanteMedioPago_ChequeId
ON ComprobanteMedioPago(ChequeId)
WHERE ChequeId IS NOT NULL;