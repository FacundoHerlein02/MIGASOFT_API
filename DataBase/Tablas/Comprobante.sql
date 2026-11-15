USE MIGASOFT;
GO

CREATE TABLE Comprobante
(
	Id INT IDENTITY(1,1) NOT NULL,
	TipoComprobanteId INT NOT NULL,
	SecuenciaNumericaId INT NOT NULL,
	SucursalId INT NOT NULL,
	/* Numero completo, congelado al emitir: fiscal usa PuntoVenta, interno usa Prefijo.
	   Nunca los dos, igual que en SecuenciaNumerica. La serie solo aporta el contador. */
	PuntoVenta SMALLINT NULL,
	Prefijo VARCHAR(10) NULL,
	Numero BIGINT NOT NULL,
	Fecha DATE NOT NULL,
	ClienteId INT NOT NULL,
	/* NULL = contado o tarjeta. NOT NULL = la venta vive en la cuenta corriente. */
	ClienteCuentaCorrienteId INT NULL,
	MonedaId INT NOT NULL,
	/* Tipo de cambio congelado al emitir. */
	Cotizacion DECIMAL(18,6) NOT NULL CONSTRAINT DF_Comprobante_Cotizacion DEFAULT 1,
	CondicionVentaId INT NOT NULL,
	PlanFinanciacionId INT NULL,
	/* Congelada del plan al emitir. */
	CantidadCuotas SMALLINT NOT NULL CONSTRAINT DF_Comprobante_CantidadCuotas DEFAULT 1,
	SubTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_SubTotal DEFAULT 0,
	Descuento DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Descuento DEFAULT 0,
	IVA DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_IVA DEFAULT 0,
	PercepcionIIBB DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_PercepcionIIBB DEFAULT 0,
	Total DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Total DEFAULT 0,
	/* 0 = el documento no mueve stock: nota de credito por dinero, bonificacion, reintegro.
	   El movimiento, si existe, solo alcanza a las lineas con Articulo.ControlaStock = 1. */
	AfectaStock BIT NOT NULL CONSTRAINT DF_Comprobante_AfectaStock DEFAULT 1,
	/* Comprobante asociado (ARCA CbtesAsoc). Una NC apunta siempre a la factura que modifica. */
	ComprobanteOrigenId INT NULL,
	/* CAE = autorizacion en linea. CAEA = anticipado (contingencia). CAI = preimpreso historico. */
	TipoAutorizacion VARCHAR(4) NULL,
	/* Receptor declarado a ARCA. Puede diferir del cliente del maestro. */
	ReceptorDocTipo SMALLINT NULL,
	ReceptorDocNro VARCHAR(20) NULL,
	ReceptorNombre VARCHAR(150) NULL,
	CAE VARCHAR(14) NULL,
	CAEVencimiento DATE NULL,
	Observaciones VARCHAR(500) NULL,
	/* Un comprobante no se borra: se anula. El numero queda consumido para siempre. */
	Anulado BIT NOT NULL CONSTRAINT DF_Comprobante_Anulado DEFAULT 0,
	MotivoAnulacion VARCHAR(200) NULL,
	AnuladoUserId INT NULL,
	AnuladoDateUtc DATETIME2(3) NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Comprobante_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_Comprobante PRIMARY KEY (Id),

	CONSTRAINT FK_Comprobante_TipoComprobante
	FOREIGN KEY (TipoComprobanteId) REFERENCES TipoComprobante(Id),
	CONSTRAINT FK_Comprobante_SecuenciaNumerica
	FOREIGN KEY (SecuenciaNumericaId) REFERENCES SecuenciaNumerica(Id),
	CONSTRAINT FK_Comprobante_Sucursal
	FOREIGN KEY (SucursalId) REFERENCES Sucursal(Id),
	CONSTRAINT FK_Comprobante_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
	CONSTRAINT FK_Comprobante_ClienteCuentaCorriente
	FOREIGN KEY (ClienteCuentaCorrienteId) REFERENCES ClienteCuentaCorriente(Id),
	CONSTRAINT FK_Comprobante_Moneda
	FOREIGN KEY (MonedaId) REFERENCES Moneda(Id),
	CONSTRAINT FK_Comprobante_CondicionVenta
	FOREIGN KEY (CondicionVentaId) REFERENCES CondicionVenta(Id),
	CONSTRAINT FK_Comprobante_PlanFinanciacion
	FOREIGN KEY (PlanFinanciacionId) REFERENCES PlanFinanciacion(Id),
	CONSTRAINT FK_Comprobante_ComprobanteOrigen
	FOREIGN KEY (ComprobanteOrigenId) REFERENCES Comprobante(Id),

	CONSTRAINT CK_Comprobante_Numero
	CHECK (Numero > 0),

	/* Un comprobante tiene punto de venta o prefijo, nunca los dos, nunca ninguno. */
	CONSTRAINT CK_Comprobante_Serie
	CHECK (
		(PuntoVenta IS NOT NULL AND Prefijo IS NULL)
		OR
		(PuntoVenta IS NULL AND Prefijo IS NOT NULL)
	),

	CONSTRAINT CK_Comprobante_PuntoVenta
	CHECK (PuntoVenta IS NULL OR (PuntoVenta >= 1 AND PuntoVenta <= 9999)),

	CONSTRAINT CK_Comprobante_Prefijo
	CHECK (Prefijo IS NULL OR LEN(LTRIM(RTRIM(Prefijo))) > 0),

	CONSTRAINT CK_Comprobante_Cotizacion
	CHECK (Cotizacion > 0),

	CONSTRAINT CK_Comprobante_CantidadCuotas
	CHECK (CantidadCuotas >= 1),

	CONSTRAINT CK_Comprobante_Importes
	CHECK (SubTotal >= 0 AND Descuento >= 0 AND IVA >= 0
	       AND PercepcionIIBB >= 0 AND Total >= 0),

	CONSTRAINT CK_Comprobante_OrigenDistinto
	CHECK (ComprobanteOrigenId IS NULL OR ComprobanteOrigenId <> Id),

	CONSTRAINT CK_Comprobante_TipoAutorizacion
	CHECK (TipoAutorizacion IS NULL OR TipoAutorizacion IN ('CAE', 'CAEA', 'CAI')),

	/* Si hay CAE, se sabe con que modo se obtuvo. */
	CONSTRAINT CK_Comprobante_CAEConAutorizacion
	CHECK (CAE IS NULL OR TipoAutorizacion IS NOT NULL),

	/* El vencimiento del CAE no existe sin CAE. */
	CONSTRAINT CK_Comprobante_CAEVencimiento
	CHECK (CAEVencimiento IS NULL OR CAE IS NOT NULL),

	/* Si se declara tipo de documento distinto de "sin identificar",
	   el numero de documento es obligatorio. */
	CONSTRAINT CK_Comprobante_Receptor
	CHECK (ReceptorDocTipo IS NULL OR ReceptorDocTipo = 99 OR ReceptorDocNro IS NOT NULL),

	/* Anulado y no anulado son dos estados completos. No hay estado intermedio. */
	CONSTRAINT CK_Comprobante_Anulado
	CHECK (
		   (Anulado = 0 AND MotivoAnulacion IS NULL
		               AND AnuladoUserId IS NULL AND AnuladoDateUtc IS NULL)
		OR (Anulado = 1 AND MotivoAnulacion IS NOT NULL
		               AND LEN(LTRIM(RTRIM(MotivoAnulacion))) > 0
		               AND AnuladoUserId IS NOT NULL AND AnuladoDateUtc IS NOT NULL)
	)
)

/* La numeracion dentro de una serie no se repite nunca.
   Sin filtro: el comprobante anulado tambien ocupa su numero. */
CREATE UNIQUE INDEX UX_Comprobante_Serie_Numero
ON Comprobante(SecuenciaNumericaId, Numero);

/* Busqueda directa del documento por su numero impreso. */
CREATE INDEX IX_Comprobante_PuntoVenta_Numero
ON Comprobante(PuntoVenta, Numero)
WHERE PuntoVenta IS NOT NULL;

CREATE INDEX IX_Comprobante_Prefijo_Numero
ON Comprobante(Prefijo, Numero)
WHERE Prefijo IS NOT NULL;

/* Historial de un cliente y estado de cuenta. */
CREATE INDEX IX_Comprobante_Cliente_Fecha
ON Comprobante(ClienteId, Fecha);

CREATE INDEX IX_Comprobante_ClienteCuentaCorriente_Fecha
ON Comprobante(ClienteCuentaCorrienteId, Fecha)
WHERE ClienteCuentaCorrienteId IS NOT NULL;

/* Reportes por periodo, por tipo y por sucursal. */
CREATE INDEX IX_Comprobante_Fecha
ON Comprobante(Fecha);

CREATE INDEX IX_Comprobante_TipoComprobante_Fecha
ON Comprobante(TipoComprobanteId, Fecha);

CREATE INDEX IX_Comprobante_Sucursal_Fecha
ON Comprobante(SucursalId, Fecha);

/* Trazabilidad de notas de credito y deudores. */
CREATE INDEX IX_Comprobante_ComprobanteOrigenId
ON Comprobante(ComprobanteOrigenId)
WHERE ComprobanteOrigenId IS NOT NULL;