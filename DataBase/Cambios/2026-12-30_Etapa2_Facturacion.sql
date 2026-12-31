/* ============================================================================
   Etapa 2 (facturacion): lleva una base existente al esquema de DataBase/Tablas.
   No borra datos. Es todo o nada: si algo falla, no queda ningun cambio aplicado.
   Se corre una sola vez; una base creada desde cero con DataBase/Tablas no lo necesita.
   Despues: scaffold (Documentacion/DbFirst_Scaffold.txt).
   ============================================================================ */
USE MIGASOFT;
GO

/* Los indices filtrados lo exigen, y sqlcmd arranca con esto apagado. */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

SET XACT_ABORT ON;
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

BEGIN TRANSACTION;

/* ---------------------------------------------------------------- Tablas nuevas */
/* Puntos de venta habilitados en ARCA. Numeran los comprobantes fiscales, por tipo de comprobante.
   Que sucursal usa cada uno lo dice Sucursal.PuntoVentaId: varias pueden compartir el mismo. */
CREATE TABLE PuntoVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* El numero dado de alta en ARCA. No cambia: numera los comprobantes ya emitidos. */
	Numero SMALLINT NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_PuntoVenta_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_PuntoVenta_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_PuntoVenta_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_PuntoVenta PRIMARY KEY (Id),

	CONSTRAINT FK_PuntoVenta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PuntoVenta_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PuntoVenta_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	/* Mismo rango que Documento.PuntoVenta y SecuenciaNumerica.PuntoVenta. */
	CONSTRAINT CK_PuntoVenta_Numero
	CHECK (Numero >= 1 AND Numero <= 9999),

	CONSTRAINT CK_PuntoVenta_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

/* Sin filtro de IsDeleted: ARCA no deja volver a usar un punto de venta dado de baja. */
CREATE UNIQUE INDEX UX_PuntoVenta_Numero
ON PuntoVenta(Numero);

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

/* ---------------------------------------------------------------- Sucursal y Localidad */
ALTER TABLE Sucursal ADD
	PuntoVentaId INT NULL
		CONSTRAINT FK_Sucursal_PuntoVenta FOREIGN KEY REFERENCES PuntoVenta(Id),
	RowVersion ROWVERSION NOT NULL;

ALTER TABLE Localidad ADD RowVersion ROWVERSION NOT NULL;

/* ---------------------------------------------------------------- Comprobante */
ALTER TABLE Comprobante ALTER COLUMN CondicionVentaId INT NULL;

/* ---------------------------------------------------------------- ComprobanteDetalle
   Lo que usa una columna recien agregada va en EXEC: en el mismo lote todavia no existe. */
ALTER TABLE ComprobanteDetalle ALTER COLUMN ArticuloId INT NULL;

ALTER TABLE ComprobanteDetalle ADD
	UnidadSimbolo VARCHAR(10) NULL,
	DetalleOrigenId INT NULL
		CONSTRAINT FK_ComprobanteDetalle_DetalleOrigen FOREIGN KEY REFERENCES ComprobanteDetalle(Id);

/* Los renglones que ya existan toman la unidad actual de su articulo. */
EXEC(N'
UPDATE d SET UnidadSimbolo = u.Simbolo
FROM ComprobanteDetalle d
JOIN Articulo a ON a.Id = d.ArticuloId
JOIN UnidadMedida u ON u.Id = a.UnidadMedidaId;');

EXEC(N'
ALTER TABLE ComprobanteDetalle ADD
	CONSTRAINT CK_ComprobanteDetalle_ArticuloUnidad
	CHECK (
		(ArticuloId IS NULL AND UnidadSimbolo IS NULL)
		OR
		(ArticuloId IS NOT NULL AND UnidadSimbolo IS NOT NULL)
	),
	CONSTRAINT CK_ComprobanteDetalle_DetalleOrigen
	CHECK (DetalleOrigenId IS NULL OR (ArticuloId IS NOT NULL AND DetalleOrigenId <> Id));');

EXEC(N'
CREATE INDEX IX_ComprobanteDetalle_DetalleOrigenId
ON ComprobanteDetalle(DetalleOrigenId)
INCLUDE (ComprobanteId, Cantidad)
WHERE DetalleOrigenId IS NOT NULL;');

/* ---------------------------------------------------------------- Semillas (las mismas de cada tabla) */
INSERT INTO SecuenciaObjeto (Codigo, Descripcion, CortaPorAnio, RequierePuntoVenta, Activo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.CortaPorAnio, v.RequierePuntoVenta, 1, @AuditUserId
FROM (VALUES
	('MOVIMIENTO_STOCK', 'Movimientos de stock', 0, 0),
	/* Fiscal: la numera el punto de venta, por tipo de comprobante, y nunca corta por anio. */
	('COMPROBANTE',      'Comprobantes',         0, 1)
) AS v (Codigo, Descripcion, CortaPorAnio, RequierePuntoVenta)
WHERE NOT EXISTS (SELECT 1 FROM SecuenciaObjeto s WHERE s.Codigo = v.Codigo AND s.IsDeleted = 0);

INSERT INTO TipoComprobante
	(TipoComprobanteGrupoId, Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Activo, CreateUserId)
SELECT g.Id, v.Codigo, v.Descripcion, v.Abreviatura, v.CodigoARCA, v.Letra, v.Signo, v.ImpactoStock, 1, @AuditUserId
FROM (VALUES
	('FACTA', 'Factura A',         'FA',  1,  'A', 'D', 'R',  'FACTURAS_CLIENTES'),
	('FACTB', 'Factura B',         'FB',  6,  'B', 'D', 'R',  'FACTURAS_CLIENTES'),
	('FACTC', 'Factura C',         'FC',  11, 'C', 'D', 'R',  'FACTURAS_CLIENTES'),
	('NCA',   'Nota de Credito A', 'NCA', 3,  'A', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NCB',   'Nota de Credito B', 'NCB', 8,  'B', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NCC',   'Nota de Credito C', 'NCC', 13, 'C', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NDA',   'Nota de Debito A',  'NDA', 2,  'A', 'D', NULL, 'NOTAS_DEBITO_CLIENTES'),
	('NDB',   'Nota de Debito B',  'NDB', 7,  'B', 'D', NULL, 'NOTAS_DEBITO_CLIENTES'),
	('NDC',   'Nota de Debito C',  'NDC', 12, 'C', 'D', NULL, 'NOTAS_DEBITO_CLIENTES')
) AS v (Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Grupo)
JOIN TipoComprobanteGrupo g ON g.Codigo = v.Grupo AND g.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM TipoComprobante t WHERE t.Codigo = v.Codigo AND t.IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM PlanFinanciacion WHERE MarcaTarjetaId IS NULL AND CantidadCuotas = 1 AND IsDeleted = 0)
BEGIN
	INSERT INTO PlanFinanciacion
		(Descripcion, MarcaTarjetaId, CantidadCuotas, Coeficiente, MesesPrimerVencimiento, MesesEntreVencimientos, Activo, CreateUserId)
	VALUES
		('Cuenta Corriente 1 cuota sin interes', NULL, 1, 1.000000, 1, 1, 1, @AuditUserId);
END

COMMIT TRANSACTION;
GO
