USE MIGASOFT;
GO

/* Kardex general de articulos: cada movimiento de stock, siempre originado por un documento
   (venta, ajuste, transferencia, compra...). Solo insercion: sin RowVersion ni baja.
   El origen sale del documento: Documento -> TipoComprobante -> TipoComprobanteGrupo. */
CREATE TABLE ArticuloKardex
(
	Id INT IDENTITY(1,1) NOT NULL,
	DocumentoId INT NOT NULL,
	/* Renglon del documento que genero el movimiento. */
	DocumentoLinea SMALLINT NOT NULL,
	ArticuloId INT NOT NULL,
	/* Copiada del documento: la consulta del kardex por sucursal no necesita JOIN. */
	SucursalId INT NOT NULL,
	/* 'S' suma, 'R' resta. Congelado del tipo de comprobante al registrar: si despues cambia
	   el ImpactoStock del tipo, el historial no cambia de signo. */
	Impacto CHAR(1) NOT NULL,
	FechaMovimiento DATETIME2(3) NOT NULL,
	/* En la unidad base del articulo. Escala igual que ComprobanteDetalle.Cantidad. */
	Cantidad DECIMAL(18,4) NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ArticuloKardex_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ArticuloKardex PRIMARY KEY (Id),

	CONSTRAINT FK_ArticuloKardex_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ArticuloKardex_Documento
	FOREIGN KEY (DocumentoId) REFERENCES Documento(Id),
	CONSTRAINT FK_ArticuloKardex_Articulo
	FOREIGN KEY (ArticuloId) REFERENCES Articulo(Id),
	CONSTRAINT FK_ArticuloKardex_Sucursal
	FOREIGN KEY (SucursalId) REFERENCES Sucursal(Id),

	CONSTRAINT CK_ArticuloKardex_Impacto
	CHECK (Impacto IN ('S', 'R')),

	/* No permitir cantidades en cero ni negativas: el signo lo da Impacto. */
	CONSTRAINT CK_ArticuloKardex_Cantidad
	CHECK (Cantidad > 0),

	CONSTRAINT CK_ArticuloKardex_DocumentoLinea
	CHECK (DocumentoLinea > 0)
)

/* Cada renglon de un documento genera a lo sumo un movimiento. Tambien sirve para buscar por documento. */
CREATE UNIQUE INDEX UX_ArticuloKardex_Documento_Linea
ON ArticuloKardex(DocumentoId, DocumentoLinea);

/* Historial de un articulo en una sucursal. */
CREATE INDEX IX_ArticuloKardex_Articulo_Sucursal_Fecha
ON ArticuloKardex(ArticuloId, SucursalId, FechaMovimiento DESC)
INCLUDE (DocumentoId, Impacto, Cantidad);

/* Movimientos de una sucursal en un periodo. */
CREATE INDEX IX_ArticuloKardex_Sucursal_Fecha
ON ArticuloKardex(SucursalId, FechaMovimiento DESC)
INCLUDE (ArticuloId, DocumentoId, Impacto, Cantidad);
