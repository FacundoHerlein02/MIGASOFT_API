/* ============================================================================
   Etapa 2, paso 3 (factura de contado): lleva una base existente al esquema de DataBase/Tablas.
   Va despues de 2026-12-30_Etapa2_CatalogosVenta.sql.
   Quita Comprobante.PercepcionIIBB: pasa a DocumentoTributo, con su desglose por provincia.
   Todos los articulos existentes quedan como gravados. No borra ningun otro dato.
   Es todo o nada: si algo falla, no queda ningun cambio aplicado.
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

/* Los importes nuevos no se pueden deducir de un comprobante ya cargado: habria que convertirlo a mano. */
IF EXISTS (SELECT 1 FROM Comprobante)
	THROW 50000, 'Ya hay comprobantes cargados: hay que decidir como separar sus importes antes de seguir. No se aplico ningun cambio.', 1;

/* ---------------------------------------------------------------- Tablas nuevas */
/* Que clase de impuesto o percepcion puede llevar un documento, ademas del IVA (que tiene AlicuotaIVA).
   Es un catalogo de sistema: se carga solo por script. No guarda provincias ni porcentajes: "Percepcion
   de IIBB" es una sola fila, y la provincia y la alicuota van en cada DocumentoTributo. */
CREATE TABLE TipoTributo
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Codigo estable para la aplicacion. La descripcion puede cambiar, el codigo no. */
	Codigo VARCHAR(30) NOT NULL,
	Descripcion VARCHAR(60) NOT NULL,
	/* Codigo de ARCA (WSFEv1, Tributo.Id). Dos tipos propios pueden informarse con el mismo. */
	CodigoArca SMALLINT NOT NULL,
	/* 1 = provincial o municipal: el tributo tiene que decir de que provincia es. Lo valida el caso de
	   uso: un CHECK no cruza tablas. */
	RequiereProvincia BIT NOT NULL CONSTRAINT DF_TipoTributo_RequiereProvincia DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_TipoTributo_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoTributo_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoTributo_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoTributo PRIMARY KEY (Id),

	CONSTRAINT FK_TipoTributo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoTributo_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoTributo_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TipoTributo_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_TipoTributo_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_TipoTributo_CodigoArca
	CHECK (CodigoArca > 0)
)

CREATE UNIQUE INDEX UX_TipoTributo_Codigo
ON TipoTributo(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_TipoTributo_Descripcion
ON TipoTributo(Descripcion)
WHERE IsDeleted = 0;

/* Los tributos de un documento, sin el IVA: una fila por tipo y jurisdiccion. Una venta con percepcion de
   IIBB de dos provincias lleva dos filas. Cuelga de Documento para que ventas y, a futuro, compras usen la
   misma tabla: el tipo de documento dice si la percepcion se cobro o la cobraron.
   Todo queda congelado al emitir: el padron cambia y el documento no. No se edita ni se borra. */
CREATE TABLE DocumentoTributo
(
	Id INT IDENTITY(1,1) NOT NULL,
	DocumentoId INT NOT NULL,
	TipoTributoId INT NOT NULL,
	/* Jurisdiccion. NULL = tributo nacional. */
	ProvinciaId INT NULL,
	/* Lo que se imprime. En un tributo municipal dice de que municipio es. */
	Descripcion VARCHAR(100) NOT NULL,
	BaseImponible DECIMAL(18,2) NOT NULL,
	/* Porcentaje. 0 = importe fijo, sin alicuota. */
	Alicuota DECIMAL(7,4) NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_DocumentoTributo_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_DocumentoTributo PRIMARY KEY (Id),

	CONSTRAINT FK_DocumentoTributo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_DocumentoTributo_Documento
	FOREIGN KEY (DocumentoId) REFERENCES Documento(Id),
	CONSTRAINT FK_DocumentoTributo_TipoTributo
	FOREIGN KEY (TipoTributoId) REFERENCES TipoTributo(Id),
	CONSTRAINT FK_DocumentoTributo_Provincia
	FOREIGN KEY (ProvinciaId) REFERENCES Provincia(Id),

	CONSTRAINT CK_DocumentoTributo_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_DocumentoTributo_BaseImponible
	CHECK (BaseImponible >= 0),

	CONSTRAINT CK_DocumentoTributo_Alicuota
	CHECK (Alicuota >= 0 AND Alicuota <= 100),

	/* Un tributo en cero no se cobro: no lleva fila. */
	CONSTRAINT CK_DocumentoTributo_Importe
	CHECK (Importe > 0)
)

/* El mismo tributo de la misma jurisdiccion no se cobra dos veces en un documento. Dos municipios de una
   provincia se distinguen por la descripcion. Los NULL de ProvinciaId cuentan como valor. */
CREATE UNIQUE INDEX UX_DocumentoTributo_Documento_Tipo_Provincia
ON DocumentoTributo(DocumentoId, TipoTributoId, ProvinciaId, Descripcion);

/* Total de un tributo por jurisdiccion en un periodo. */
CREATE INDEX IX_DocumentoTributo_TipoTributo_Provincia
ON DocumentoTributo(TipoTributoId, ProvinciaId)
INCLUDE (DocumentoId, BaseImponible, Importe);

/* ---------------------------------------------------------------- Comprobante */
ALTER TABLE Comprobante DROP
	CONSTRAINT CK_Comprobante_Importes,
	CONSTRAINT DF_Comprobante_PercepcionIIBB,
	COLUMN PercepcionIIBB;

ALTER TABLE Comprobante ADD
	ClaveEmision UNIQUEIDENTIFIER NULL,
	NetoGravado DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_NetoGravado DEFAULT 0,
	NoGravado DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_NoGravado DEFAULT 0,
	Exento DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_Exento DEFAULT 0,
	OtrosTributos DECIMAL(18,2) NOT NULL CONSTRAINT DF_Comprobante_OtrosTributos DEFAULT 0;

/* Lo que usa una columna recien agregada va en EXEC: en el mismo lote todavia no existe. */
EXEC(N'
ALTER TABLE Comprobante ADD
	CONSTRAINT CK_Comprobante_Importes
	CHECK (SubTotal >= 0 AND Descuento >= 0 AND NetoGravado >= 0 AND NoGravado >= 0
	       AND Exento >= 0 AND IVA >= 0 AND OtrosTributos >= 0 AND Total >= 0),
	CONSTRAINT CK_Comprobante_Neto
	CHECK (CondicionVentaId IS NULL
	       OR SubTotal - Descuento = NetoGravado + NoGravado + Exento),
	CONSTRAINT CK_Comprobante_Total
	CHECK (CondicionVentaId IS NULL
	       OR Total = NetoGravado + NoGravado + Exento + IVA + OtrosTributos);

CREATE UNIQUE INDEX UX_Comprobante_ClaveEmision
ON Comprobante(ClaveEmision)
WHERE ClaveEmision IS NOT NULL;');

/* ---------------------------------------------------------------- ComprobanteDetalle */
ALTER TABLE ComprobanteDetalle ADD TratamientoIVA CHAR(1) NOT NULL;

EXEC(N'
ALTER TABLE ComprobanteDetalle ADD
	CONSTRAINT CK_ComprobanteDetalle_TratamientoIVA
	CHECK (TratamientoIVA IN (''G'', ''E'', ''N'')),
	CONSTRAINT CK_ComprobanteDetalle_SinIVA
	CHECK (TratamientoIVA = ''G'' OR (AlicuotaIVA = 0 AND IVA = 0));');

/* ---------------------------------------------------------------- Articulo */
ALTER TABLE Articulo ADD TratamientoIVA CHAR(1) NOT NULL CONSTRAINT DF_Articulo_TratamientoIVA DEFAULT 'G';

EXEC(N'
ALTER TABLE Articulo ADD
	CONSTRAINT CK_Articulo_TratamientoIVA
	CHECK (TratamientoIVA IN (''G'', ''E'', ''N''));');

/* ---------------------------------------------------------------- Cliente */
ALTER TABLE Cliente ADD EsConsumidorFinal BIT NOT NULL CONSTRAINT DF_Cliente_EsConsumidorFinal DEFAULT 0;

EXEC(N'
CREATE UNIQUE INDEX UX_Cliente_EsConsumidorFinal
ON Cliente(EsConsumidorFinal)
WHERE EsConsumidorFinal = 1 AND IsDeleted = 0;');

/* ---------------------------------------------------------------- Semillas (las mismas de cada tabla) */
INSERT INTO TipoTributo (Codigo, Descripcion, CodigoArca, RequiereProvincia, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.CodigoArca, v.RequiereProvincia, @AuditUserId
FROM (VALUES
	('IMPUESTO_NACIONAL',              'Impuestos nacionales',                 1,  0),
	('IMPUESTO_PROVINCIAL',            'Impuestos provinciales',               2,  1),
	('IMPUESTO_MUNICIPAL',             'Impuestos municipales',                3,  1),
	('IMPUESTO_INTERNO',               'Impuestos internos',                   4,  0),
	('INGRESOS_BRUTOS',                'Ingresos brutos',                      5,  1),
	('PERCEPCION_IVA',                 'Percepcion de IVA',                    6,  0),
	('PERCEPCION_IIBB',                'Percepcion de IIBB',                   7,  1),
	('PERCEPCION_MUNICIPAL',           'Percepcion municipal',                 8,  1),
	('OTRAS_PERCEPCIONES',             'Otras percepciones',                   9,  0),
	('PERCEPCION_IVA_NO_CATEGORIZADO', 'Percepcion de IVA a no categorizados', 13, 0),
	('OTROS',                          'Otros tributos',                       99, 0)
) AS v (Codigo, Descripcion, CodigoArca, RequiereProvincia)
WHERE NOT EXISTS (SELECT 1 FROM TipoTributo t WHERE t.Codigo = v.Codigo AND t.IsDeleted = 0);

INSERT INTO Permiso (Codigo, Descripcion, Modulo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.Modulo, @AuditUserId
FROM (VALUES
	('COMPROBANTES_VER',            'Consultar comprobantes de venta',             'Facturacion'),
	('COMPROBANTES_EMITIR',         'Emitir facturas',                             'Facturacion'),
	('COMPROBANTES_CAMBIAR_PRECIO', 'Cambiar el precio o dar un descuento al vender', 'Facturacion')
) AS v (Codigo, Descripcion, Modulo)
WHERE NOT EXISTS (SELECT 1 FROM Permiso p WHERE p.Codigo = v.Codigo AND p.IsDeleted = 0);

INSERT INTO GrupoPermiso (GrupoId, PermisoId, CreateUserId)
SELECT g.Id, p.Id, @AuditUserId
FROM Grupo g
CROSS JOIN Permiso p
WHERE g.Codigo = 'ADMINISTRADORES' AND g.IsDeleted = 0 AND p.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM GrupoPermiso gp WHERE gp.GrupoId = g.Id AND gp.PermisoId = p.Id AND gp.IsDeleted = 0);

COMMIT TRANSACTION;
GO
