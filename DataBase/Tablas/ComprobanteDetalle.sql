USE MIGASOFT;
GO

CREATE TABLE ComprobanteDetalle
(
	Id INT IDENTITY(1,1) NOT NULL,
	ComprobanteId INT NOT NULL,
	/* Orden de carga y de impresion de la linea dentro del comprobante. */
	Orden SMALLINT NOT NULL,
	/* A = articulo, I = interes de la financiacion, C = otro concepto (una nota de credito o de debito por importe).
	   Los reportes separan lo vendido del interes por esta columna, nunca por la descripcion. */
	TipoRenglon CHAR(1) NOT NULL,
	/* NULL = el renglon no es de un articulo. */
	ArticuloId INT NULL,
	/* Simbolo de la unidad base del articulo, congelado al emitir. NULL en un renglon de concepto. */
	UnidadSimbolo VARCHAR(10) NULL,
	/* Solo en una devolucion: el renglon de la factura que se devuelve. De ahi salen el precio, el
	   descuento y la alicuota, y contra ese renglon se controla cuanto queda por devolver.
	   Que sea de la factura de origen y no supere lo vendido lo valida el caso de uso. */
	DetalleOrigenId INT NULL,
	/* Descripcion congelada: un reprint debe mostrar el texto de la epoca. */
	Descripcion VARCHAR(200) NOT NULL,
	Cantidad DECIMAL(18,4) NOT NULL,
	PrecioUnitario DECIMAL(18,4) NOT NULL,
	Descuento DECIMAL(18,2) NOT NULL CONSTRAINT DF_ComprobanteDetalle_Descuento DEFAULT 0,
	/* Congelado del articulo: G = gravado, E = exento, N = no gravado. Gravado al 0 % no es exento. */
	TratamientoIVA CHAR(1) NOT NULL,
	AlicuotaIVAId INT NOT NULL,
	/* Porcentaje congelado: una ley cambia el 21% y las facturas viejas no. */
	AlicuotaIVA DECIMAL(5,2) NOT NULL,
	Neto DECIMAL(18,2) NOT NULL CONSTRAINT DF_ComprobanteDetalle_Neto DEFAULT 0,
	IVA DECIMAL(18,2) NOT NULL CONSTRAINT DF_ComprobanteDetalle_IVA DEFAULT 0,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ComprobanteDetalle_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ComprobanteDetalle PRIMARY KEY (Id),

	CONSTRAINT FK_ComprobanteDetalle_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ComprobanteDetalle_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),
	CONSTRAINT FK_ComprobanteDetalle_Articulo
	FOREIGN KEY (ArticuloId) REFERENCES Articulo(Id),
	CONSTRAINT FK_ComprobanteDetalle_AlicuotaIVA
	FOREIGN KEY (AlicuotaIVAId) REFERENCES AlicuotaIVA(Id),
	CONSTRAINT FK_ComprobanteDetalle_DetalleOrigen
	FOREIGN KEY (DetalleOrigenId) REFERENCES ComprobanteDetalle(Id),

	/* El renglon de articulo siempre lleva uno; el interes y el concepto, nunca. */
	CONSTRAINT CK_ComprobanteDetalle_TipoRenglon
	CHECK (
		(TipoRenglon = 'A' AND ArticuloId IS NOT NULL)
		OR
		(TipoRenglon IN ('I', 'C') AND ArticuloId IS NULL)
	),

	/* Un articulo siempre lleva su unidad; un concepto, ninguna de las dos. */
	CONSTRAINT CK_ComprobanteDetalle_ArticuloUnidad
	CHECK (
		(ArticuloId IS NULL AND UnidadSimbolo IS NULL)
		OR
		(ArticuloId IS NOT NULL AND UnidadSimbolo IS NOT NULL)
	),

	/* Solo se devuelve un articulo, y un renglon no se devuelve a si mismo. */
	CONSTRAINT CK_ComprobanteDetalle_DetalleOrigen
	CHECK (DetalleOrigenId IS NULL OR (ArticuloId IS NOT NULL AND DetalleOrigenId <> Id)),

	CONSTRAINT CK_ComprobanteDetalle_Orden
	CHECK (Orden > 0),

	CONSTRAINT CK_ComprobanteDetalle_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_ComprobanteDetalle_Cantidad
	CHECK (Cantidad > 0),

	CONSTRAINT CK_ComprobanteDetalle_PrecioUnitario
	CHECK (PrecioUnitario >= 0),

	CONSTRAINT CK_ComprobanteDetalle_Importes
	CHECK (Descuento >= 0 AND Neto >= 0 AND IVA >= 0),

	CONSTRAINT CK_ComprobanteDetalle_TratamientoIVA
	CHECK (TratamientoIVA IN ('G', 'E', 'N')),

	/* Lo exento y lo no gravado nunca llevan IVA. */
	CONSTRAINT CK_ComprobanteDetalle_SinIVA
	CHECK (TratamientoIVA = 'G' OR (AlicuotaIVA = 0 AND IVA = 0)),

	CONSTRAINT CK_ComprobanteDetalle_AlicuotaIVA
	CHECK (AlicuotaIVA >= 0 AND AlicuotaIVA <= 100)
)

CREATE UNIQUE INDEX UX_ComprobanteDetalle_Comprobante_Orden
ON ComprobanteDetalle(ComprobanteId, Orden);

/* Ventas por articulo. */
CREATE INDEX IX_ComprobanteDetalle_ArticuloId
ON ComprobanteDetalle(ArticuloId);

/* Cuanto se devolvio de cada renglon de una factura. */
CREATE INDEX IX_ComprobanteDetalle_DetalleOrigenId
ON ComprobanteDetalle(DetalleOrigenId)
INCLUDE (ComprobanteId, Cantidad)
WHERE DetalleOrigenId IS NOT NULL;