USE MIGASOFT;
GO

/* Comprobante de clientes: facturas, notas de credito y debito, recibos.
   Extiende a Documento (relacion 1 a 1, mismo Id): tipo, serie, numero, fecha, origen,
   anulacion y auditoria viven alla. Aca solo lo propio de un comprobante de cliente. */
CREATE TABLE Comprobante
(
	/* Mismo Id que su Documento: no es IDENTITY, lo genera la cabecera. */
	Id INT NOT NULL,
	ClienteId INT NOT NULL,
	/* NULL = contado o tarjeta. NOT NULL = la venta vive en la cuenta corriente. */
	ClienteCuentaCorrienteId INT NULL,
	MonedaId INT NOT NULL,
	/* Tipo de cambio congelado al emitir. */
	Cotizacion DECIMAL(18,6) NOT NULL CONSTRAINT DF_Comprobante_Cotizacion DEFAULT 1,
	/* NULL solo en un recibo: cobra, no vende. Que una factura la lleve lo exige el caso de uso. */
	CondicionVentaId INT NULL,
	PlanFinanciacionId INT NULL,
	/* Congelada del plan al emitir. */
	CantidadCuotas SMALLINT NOT NULL CONSTRAINT DF_Comprobante_CantidadCuotas DEFAULT 1,
	/* Codigo unico que manda quien emite: si el mismo pedido llega dos veces, se emite una sola vez. */
	ClaveEmision UNIQUEIDENTIFIER NULL,
	/* Suma de los renglones sin IVA, antes de descuentos. */
	SubTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_SubTotal DEFAULT 0,
	Descuento DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Descuento DEFAULT 0,
	/* SubTotal - Descuento, separado como lo pide ARCA: ImpNeto, ImpTotConc e ImpOpEx. */
	NetoGravado DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_NetoGravado DEFAULT 0,
	NoGravado DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_NoGravado DEFAULT 0,
	Exento DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Exento DEFAULT 0,
	/* El desglose por alicuota sale de agrupar ComprobanteDetalle. */
	IVA DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_IVA DEFAULT 0,
	/* Todos los tributos menos el IVA. El desglose por tipo y provincia esta en DocumentoTributo. */
	OtrosTributos DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_OtrosTributos DEFAULT 0,
	Total DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Total DEFAULT 0,
	/* 0 = el documento no mueve stock: nota de credito por dinero, bonificacion, reintegro.
	   El movimiento, si existe, solo alcanza a las lineas con Articulo.ControlaStock = 1. */
	AfectaStock BIT NOT NULL CONSTRAINT DF_Comprobante_AfectaStock DEFAULT 1,
	/* CAE = autorizacion en linea. CAEA = anticipado (contingencia). CAI = preimpreso historico. */
	TipoAutorizacion VARCHAR(4) NULL,
	/* Receptor declarado a ARCA. Puede diferir del cliente del maestro. */
	ReceptorDocTipo SMALLINT NULL,
	ReceptorDocNro VARCHAR(20) NULL,
	ReceptorNombre VARCHAR(150) NULL,
	/* Condicion de IVA que tenia el cliente al emitir: si despues cambia, el comprobante conserva la suya. */
	ReceptorCategoriaIVAId INT NULL,
	CAE VARCHAR(14) NULL,
	CAEVencimiento DATE NULL,

	CONSTRAINT PK_Comprobante PRIMARY KEY (Id),

	CONSTRAINT FK_Comprobante_Documento
	FOREIGN KEY (Id) REFERENCES Documento(Id),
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
	CONSTRAINT FK_Comprobante_ReceptorCategoriaIVA
	FOREIGN KEY (ReceptorCategoriaIVAId) REFERENCES CategoriaIVA(Id),

	CONSTRAINT CK_Comprobante_Cotizacion
	CHECK (Cotizacion > 0),

	CONSTRAINT CK_Comprobante_CantidadCuotas
	CHECK (CantidadCuotas >= 1),

	CONSTRAINT CK_Comprobante_Importes
	CHECK (SubTotal >= 0 AND Descuento >= 0 AND NetoGravado >= 0 AND NoGravado >= 0
	       AND Exento >= 0 AND IVA >= 0 AND OtrosTributos >= 0 AND Total >= 0),

	/* Un recibo (sin condicion de venta) cobra, no vende: solo lleva Total. */
	CONSTRAINT CK_Comprobante_Neto
	CHECK (CondicionVentaId IS NULL
	       OR SubTotal - Descuento = NetoGravado + NoGravado + Exento),

	CONSTRAINT CK_Comprobante_Total
	CHECK (CondicionVentaId IS NULL
	       OR Total = NetoGravado + NoGravado + Exento + IVA + OtrosTributos),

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
	CHECK (ReceptorDocTipo IS NULL OR ReceptorDocTipo = 99 OR ReceptorDocNro IS NOT NULL)
)

CREATE UNIQUE INDEX UX_Comprobante_ClaveEmision
ON Comprobante(ClaveEmision)
WHERE ClaveEmision IS NOT NULL;

/* Historial de un cliente y estado de cuenta. La fecha vive en Documento. */
CREATE INDEX IX_Comprobante_ClienteId
ON Comprobante(ClienteId);

CREATE INDEX IX_Comprobante_ClienteCuentaCorrienteId
ON Comprobante(ClienteCuentaCorrienteId)
WHERE ClienteCuentaCorrienteId IS NOT NULL;
