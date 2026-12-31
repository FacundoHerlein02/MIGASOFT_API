USE MIGASOFT;
GO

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

GO

/* ----------------------------------------------------------------------------
   SEEDS - fila por fila (por Codigo): se puede agregar un tipo y volver a correr el script.
   CodigoArca: confirmar con el metodo FEParamGetTiposTributos antes de la factura electronica.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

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
