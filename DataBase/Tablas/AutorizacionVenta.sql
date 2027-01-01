USE MIGASOFT;
GO

/* Codigo de un solo uso que genera un gerente para que otro usuario emita un comprobante que la API
   rechazaria: supera el limite de credito o lleva un descuento sin permiso.
   Se marca usado en la misma transaccion que emite: si la venta falla, el codigo sigue sirviendo.
   No se edita ni se borra: el que no se va a usar se anula. */
CREATE TABLE AutorizacionVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	Motivo VARCHAR(20) NOT NULL,
	/* A quien se le vende: el codigo no sirve para otro cliente. */
	ClienteId INT NOT NULL,
	/* LIMITE_CREDITO: la cuenta que se puede pasar. Un cliente puede comprar con la suya o con la de otro titular.
	   NULL en DESCUENTO, que tambien sirve de contado. */
	ClienteCuentaCorrienteId INT NULL,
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
	/* Cuanto de lo autorizado hizo falta: por cuanto se paso del limite, o que descuento llevo la venta. */
	ImporteUsado DECIMAL(18,2) NULL,
	PorcentajeUsado DECIMAL(5,2) NULL,
	/* NULL = vigente. Solo se anula uno sin usar. */
	AnuladoUserId INT NULL,
	AnuladoDateUtc DATETIME2(3) NULL,
	/* El gerente que autorizo. No se edita ni se borra: es el registro de quien autorizo que. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_AutorizacionVenta_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_AutorizacionVenta PRIMARY KEY (Id),

	CONSTRAINT FK_AutorizacionVenta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_AutorizacionVenta_UsadoUser
	FOREIGN KEY (UsadoUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_AutorizacionVenta_AnuladoUser
	FOREIGN KEY (AnuladoUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_AutorizacionVenta_Cuenta
	FOREIGN KEY (ClienteCuentaCorrienteId) REFERENCES ClienteCuentaCorriente(Id),

	CONSTRAINT FK_AutorizacionVenta_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),

	CONSTRAINT FK_AutorizacionVenta_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),

	/* Cada motivo tiene su tope, y solo el suyo. El limite es de una cuenta; un descuento no depende de ninguna. */
	CONSTRAINT CK_AutorizacionVenta_Tope
	CHECK (
		(Motivo = 'LIMITE_CREDITO' AND ClienteCuentaCorrienteId IS NOT NULL
		 AND ImporteMaximo IS NOT NULL AND ImporteMaximo > 0 AND PorcentajeMaximo IS NULL)
		OR
		(Motivo = 'DESCUENTO' AND ClienteCuentaCorrienteId IS NULL
		 AND PorcentajeMaximo IS NOT NULL AND PorcentajeMaximo > 0 AND PorcentajeMaximo <= 100 AND ImporteMaximo IS NULL)
	),

	CONSTRAINT CK_AutorizacionVenta_IntentosFallidos
	CHECK (IntentosFallidos >= 0),

	CONSTRAINT CK_AutorizacionVenta_Expira
	CHECK (ExpiraDateUtc > CreatedDateUtc),

	/* Usada y sin usar son dos estados completos. Lo usado es del motivo y nunca supera su tope. */
	CONSTRAINT CK_AutorizacionVenta_Uso
	CHECK (
		   (ComprobanteId IS NULL AND UsadoUserId IS NULL AND UsadoDateUtc IS NULL
		    AND ImporteUsado IS NULL AND PorcentajeUsado IS NULL)
		OR (ComprobanteId IS NOT NULL AND UsadoUserId IS NOT NULL AND UsadoDateUtc IS NOT NULL
		    AND (
		           (Motivo = 'LIMITE_CREDITO' AND ImporteUsado IS NOT NULL AND ImporteUsado > 0
		            AND ImporteUsado <= ImporteMaximo AND PorcentajeUsado IS NULL)
		        OR (Motivo = 'DESCUENTO' AND PorcentajeUsado IS NOT NULL AND PorcentajeUsado > 0
		            AND PorcentajeUsado <= PorcentajeMaximo AND ImporteUsado IS NULL)
		    ))
	),

	/* Anulada dice quien y cuando, y una usada no se anula. */
	CONSTRAINT CK_AutorizacionVenta_Anulacion
	CHECK (
		   (AnuladoUserId IS NULL AND AnuladoDateUtc IS NULL)
		OR (AnuladoUserId IS NOT NULL AND AnuladoDateUtc IS NOT NULL AND ComprobanteId IS NULL)
	)
)

/* Un comprobante usa a lo sumo una autorizacion por motivo. */
CREATE UNIQUE INDEX UX_AutorizacionVenta_Comprobante_Motivo
ON AutorizacionVenta(ComprobanteId, Motivo)
WHERE ComprobanteId IS NOT NULL;

/* Las que un cliente tiene sin usar: es la busqueda al emitir. */
CREATE INDEX IX_AutorizacionVenta_Cliente_SinUsar
ON AutorizacionVenta(ClienteId, Motivo, ExpiraDateUtc)
WHERE ComprobanteId IS NULL AND AnuladoDateUtc IS NULL;
