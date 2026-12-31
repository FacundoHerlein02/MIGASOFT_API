USE MIGASOFT;
GO

/* Codigo de un solo uso que genera un gerente para que otro usuario emita un comprobante que la API
   rechazaria: supera el limite de credito o lleva un descuento sin permiso.
   Se marca usado en la misma transaccion que emite: si la venta falla, el codigo sigue sirviendo. */
CREATE TABLE AutorizacionVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	Motivo VARCHAR(20) NOT NULL,
	/* A quien se le vende: el codigo no sirve para otro cliente. */
	ClienteId INT NOT NULL,
	/* Nunca el codigo: se muestra una sola vez, al generarlo. */
	CodigoHash BINARY(32) NOT NULL,
	/* LIMITE_CREDITO: hasta cuanto se puede pasar del limite. */
	ImporteMaximo DECIMAL(18,2) NULL,
	/* DESCUENTO: hasta que porcentaje. */
	PorcentajeMaximo DECIMAL(5,2) NULL,
	ExpiraDateUtc DATETIME2(3) NOT NULL,
	/* Un codigo corto se podria adivinar probando: al llegar al tope de intentos deja de servir. */
	IntentosFallidos SMALLINT NOT NULL CONSTRAINT DF_AutorizacionVenta_IntentosFallidos DEFAULT 0,
	Observaciones VARCHAR(200) NULL,
	/* NULL = todavia sin usar. */
	ComprobanteId INT NULL,
	UsadoUserId INT NULL,
	UsadoDateUtc DATETIME2(3) NULL,
	/* El gerente que autorizo. No se edita ni se borra: es el registro de quien autorizo que. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_AutorizacionVenta_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_AutorizacionVenta PRIMARY KEY (Id),

	CONSTRAINT FK_AutorizacionVenta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_AutorizacionVenta_UsadoUser
	FOREIGN KEY (UsadoUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_AutorizacionVenta_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),

	CONSTRAINT FK_AutorizacionVenta_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),

	/* Cada motivo tiene su tope, y solo el suyo. */
	CONSTRAINT CK_AutorizacionVenta_Tope
	CHECK (
		(Motivo = 'LIMITE_CREDITO' AND ImporteMaximo IS NOT NULL AND ImporteMaximo > 0 AND PorcentajeMaximo IS NULL)
		OR
		(Motivo = 'DESCUENTO' AND PorcentajeMaximo IS NOT NULL AND PorcentajeMaximo > 0 AND PorcentajeMaximo <= 100
		 AND ImporteMaximo IS NULL)
	),

	CONSTRAINT CK_AutorizacionVenta_IntentosFallidos
	CHECK (IntentosFallidos >= 0),

	CONSTRAINT CK_AutorizacionVenta_Expira
	CHECK (ExpiraDateUtc > CreatedDateUtc),

	/* Usada y sin usar son dos estados completos. No hay estado intermedio. */
	CONSTRAINT CK_AutorizacionVenta_Uso
	CHECK (
		   (ComprobanteId IS NULL AND UsadoUserId IS NULL AND UsadoDateUtc IS NULL)
		OR (ComprobanteId IS NOT NULL AND UsadoUserId IS NOT NULL AND UsadoDateUtc IS NOT NULL)
	)
)

/* Un comprobante usa a lo sumo una autorizacion por motivo. */
CREATE UNIQUE INDEX UX_AutorizacionVenta_Comprobante_Motivo
ON AutorizacionVenta(ComprobanteId, Motivo)
WHERE ComprobanteId IS NOT NULL;

/* Las que un cliente tiene sin usar: es la busqueda al emitir. */
CREATE INDEX IX_AutorizacionVenta_Cliente_SinUsar
ON AutorizacionVenta(ClienteId, Motivo, ExpiraDateUtc)
WHERE ComprobanteId IS NULL;
