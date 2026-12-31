USE MIGASOFT;
GO

CREATE TABLE SecuenciaObjeto
(
	Id SMALLINT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(30) NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	/* Si es 1, las secuencias de este objeto se reinician por anio (Anio > 0). */
	CortaPorAnio BIT NOT NULL CONSTRAINT DF_SecuenciaObjeto_CortaPorAnio DEFAULT 0,
	/* Si es 1, la secuencia exige punto de venta (documento fiscal). */
	RequierePuntoVenta BIT NOT NULL CONSTRAINT DF_SecuenciaObjeto_RequierePuntoVenta DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_SecuenciaObjeto_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SecuenciaObjeto_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_SecuenciaObjeto_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_SecuenciaObjeto PRIMARY KEY (Id),

	CONSTRAINT FK_SecuenciaObjeto_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_SecuenciaObjeto_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_SecuenciaObjeto_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_SecuenciaObjeto_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_SecuenciaObjeto_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_SecuenciaObjeto_Codigo
ON SecuenciaObjeto(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_SecuenciaObjeto_Descripcion
ON SecuenciaObjeto(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   ---------------------------------------------------------------------------- */
--DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

--IF NOT EXISTS (SELECT 1 FROM SecuenciaObjeto)
--BEGIN
--	INSERT INTO SecuenciaObjeto (Codigo, Descripcion, CortaPorAnio, RequierePuntoVenta, Activo, CreateUserId)
--	VALUES
--		('RETENCION',          'Retenciones',              1, 0, 1, @AuditUserId),
--		('ASIENTO',            'Asientos contables',       1, 0, 1, @AuditUserId),
--		('ASIENTO_PASE',       'Pases de asiento',         1, 0, 1, @AuditUserId),
--		('CAJA',               'Movimientos de caja',      1, 0, 1, @AuditUserId),
--		('CENTRO_COSTO',       'Centros de costo',         0, 0, 1, @AuditUserId),
--		('CLIENTE_PERCEPCION', 'Percepciones de clientes', 1, 0, 1, @AuditUserId);
--END

GO

/* ----------------------------------------------------------------------------
   SEEDS ACTIVOS - fila por fila (por Codigo), para poder activar el bloque de arriba
   despues sin chocar (al activarlo, cambiar su guarda por la misma condicion por Codigo).
   MOVIMIENTO_STOCK no corta por anio: tipo + prefijo + numero identifica al documento
   para siempre, sin repetirse entre anios.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO SecuenciaObjeto (Codigo, Descripcion, CortaPorAnio, RequierePuntoVenta, Activo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.CortaPorAnio, v.RequierePuntoVenta, 1, @AuditUserId
FROM (VALUES
	('MOVIMIENTO_STOCK', 'Movimientos de stock', 0, 0),
	/* Fiscal: la numera el punto de venta, por tipo de comprobante, y nunca corta por anio. */
	('COMPROBANTE',      'Comprobantes',         0, 1)
) AS v (Codigo, Descripcion, CortaPorAnio, RequierePuntoVenta)
WHERE NOT EXISTS (SELECT 1 FROM SecuenciaObjeto s WHERE s.Codigo = v.Codigo AND s.IsDeleted = 0);