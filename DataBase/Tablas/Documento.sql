USE MIGASOFT;
GO

/* Cabecera comun de todo documento del sistema: comprobantes de clientes, movimientos de stock
   y, a futuro, comprobantes de proveedores. Lo propio de cada familia vive en su tabla hija,
   que comparte el mismo Id (relacion 1 a 1). Kardex, caja y asientos apuntan aca con una sola FK. */
CREATE TABLE Documento
(
	Id INT IDENTITY(1,1) NOT NULL,
	TipoComprobanteId INT NOT NULL,
	SecuenciaNumericaId INT NOT NULL,
	SucursalId INT NOT NULL,
	/* Numero completo, congelado al emitir: fiscal usa PuntoVenta, interno usa Prefijo.
	   Nunca los dos, igual que en SecuenciaNumerica. La serie solo aporta el contador. */
	PuntoVenta SMALLINT NULL,
	Prefijo VARCHAR(10) NULL,
	/* Anio de la serie, congelado al emitir: 0 si el objeto no corta por anio. Entra en la
	   identidad para que un contador que se reinicia cada anio no repita un numero ya usado. */
	Anio SMALLINT NOT NULL CONSTRAINT DF_Documento_Anio DEFAULT 0,
	Numero BIGINT NOT NULL,
	Fecha DATE NOT NULL,
	/* Documento que lo origina: una NC apunta a la factura que modifica (ARCA CbtesAsoc),
	   una entrada de transferencia apunta a su salida. */
	DocumentoOrigenId INT NULL,
	Observaciones VARCHAR(500) NULL,
	/* Un documento no se borra: se anula. El numero queda consumido para siempre. */
	Anulado BIT NOT NULL CONSTRAINT DF_Documento_Anulado DEFAULT 0,
	MotivoAnulacion VARCHAR(200) NULL,
	AnuladoUserId INT NULL,
	AnuladoDateUtc DATETIME2(3) NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Documento_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_Documento PRIMARY KEY (Id),

	CONSTRAINT FK_Documento_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Documento_AnuladoUser
	FOREIGN KEY (AnuladoUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Documento_TipoComprobante
	FOREIGN KEY (TipoComprobanteId) REFERENCES TipoComprobante(Id),
	CONSTRAINT FK_Documento_SecuenciaNumerica
	FOREIGN KEY (SecuenciaNumericaId) REFERENCES SecuenciaNumerica(Id),
	CONSTRAINT FK_Documento_Sucursal
	FOREIGN KEY (SucursalId) REFERENCES Sucursal(Id),
	CONSTRAINT FK_Documento_DocumentoOrigen
	FOREIGN KEY (DocumentoOrigenId) REFERENCES Documento(Id),

	CONSTRAINT CK_Documento_Numero
	CHECK (Numero > 0),

	/* Un documento tiene punto de venta o prefijo, nunca los dos, nunca ninguno. */
	CONSTRAINT CK_Documento_Serie
	CHECK (
		(PuntoVenta IS NOT NULL AND Prefijo IS NULL)
		OR
		(PuntoVenta IS NULL AND Prefijo IS NOT NULL)
	),

	CONSTRAINT CK_Documento_PuntoVenta
	CHECK (PuntoVenta IS NULL OR (PuntoVenta >= 1 AND PuntoVenta <= 9999)),

	CONSTRAINT CK_Documento_Prefijo
	CHECK (Prefijo IS NULL OR LEN(LTRIM(RTRIM(Prefijo))) > 0),

	CONSTRAINT CK_Documento_OrigenDistinto
	CHECK (DocumentoOrigenId IS NULL OR DocumentoOrigenId <> Id),

	/* Anulado y no anulado son dos estados completos. No hay estado intermedio. */
	CONSTRAINT CK_Documento_Anulado
	CHECK (
		   (Anulado = 0 AND MotivoAnulacion IS NULL
		               AND AnuladoUserId IS NULL AND AnuladoDateUtc IS NULL)
		OR (Anulado = 1 AND MotivoAnulacion IS NOT NULL
		               AND LEN(LTRIM(RTRIM(MotivoAnulacion))) > 0
		               AND AnuladoUserId IS NOT NULL AND AnuladoDateUtc IS NOT NULL)
	)
)

/* Identidad del documento: tipo + punto de venta o prefijo + anio + numero, unica para siempre.
   Los NULL de PuntoVenta y Prefijo cuentan como valor en un indice unico, asi que sirve
   para fiscales e internos. Sin filtro: el documento anulado tambien ocupa su numero. */
CREATE UNIQUE INDEX UX_Documento_Tipo_Serie_Numero
ON Documento(TipoComprobanteId, PuntoVenta, Prefijo, Anio, Numero);

/* La numeracion dentro de una serie no se repite nunca. */
CREATE UNIQUE INDEX UX_Documento_Secuencia_Numero
ON Documento(SecuenciaNumericaId, Numero);

/* Busqueda directa del documento por su numero impreso. */
CREATE INDEX IX_Documento_PuntoVenta_Numero
ON Documento(PuntoVenta, Numero)
WHERE PuntoVenta IS NOT NULL;

CREATE INDEX IX_Documento_Prefijo_Numero
ON Documento(Prefijo, Numero)
WHERE Prefijo IS NOT NULL;

/* Reportes por periodo, por tipo y por sucursal. */
CREATE INDEX IX_Documento_Fecha
ON Documento(Fecha);

CREATE INDEX IX_Documento_TipoComprobante_Fecha
ON Documento(TipoComprobanteId, Fecha);

CREATE INDEX IX_Documento_Sucursal_Fecha
ON Documento(SucursalId, Fecha);

/* Trazabilidad: notas de credito de una factura, entrada de una transferencia. */
CREATE INDEX IX_Documento_DocumentoOrigenId
ON Documento(DocumentoOrigenId)
WHERE DocumentoOrigenId IS NOT NULL;
