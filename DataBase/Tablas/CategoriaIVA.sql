USE MIGASOFT;
GO

CREATE TABLE CategoriaIVA
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(2) NOT NULL,
    Descripcion VARCHAR(50) NOT NULL,
	/* Codigo de ARCA de la condicion de IVA del receptor (WSFEv1, CondicionIVAReceptorId). */
	CodigoArca SMALLINT NOT NULL,
	/* Letra de la factura que recibe, si el emisor es responsable inscripto. ARCA rechaza otra. */
	LetraFactura CHAR(1) NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_CategoriaIVA_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_CategoriaIVA_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_CategoriaIVA PRIMARY KEY (Id),

    CONSTRAINT FK_CategoriaIVA_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_CategoriaIVA_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_CategoriaIVA_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_CategoriaIVA_CodigoArca
	CHECK (CodigoArca > 0),

	CONSTRAINT CK_CategoriaIVA_LetraFactura
	CHECK (LetraFactura IN ('A', 'B'))
)

CREATE UNIQUE INDEX UX_CategoriaIVA_Codigo
ON CategoriaIVA(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_CategoriaIVA_Descripcion
ON CategoriaIVA(Descripcion)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_CategoriaIVA_CodigoArca
ON CategoriaIVA(CodigoArca)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - catalogo de sistema: de la categoria del cliente depende la letra del comprobante.
   Son las once condiciones que define ARCA (ultima tabla del manual WSFEv1). Codigo es interno.
   Fila por fila (por Codigo): se puede agregar una categoria y volver a correr el script.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO CategoriaIVA (Codigo, Descripcion, CodigoArca, LetraFactura, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.CodigoArca, v.LetraFactura, @AuditUserId
FROM (VALUES
	('RI', 'Responsable Inscripto',                         1,  'A'),
	('MO', 'Monotributo',                                   6,  'A'),
	('EX', 'Exento',                                        4,  'B'),
	('CF', 'Consumidor Final',                              5,  'B'),
	('NC', 'No Categorizado',                               7,  'B'),
	('PE', 'Proveedor del Exterior',                        8,  'B'),
	('CE', 'Cliente del Exterior',                          9,  'B'),
	('IL', 'IVA Liberado Ley 19.640',                       10, 'B'),
	('MS', 'Monotributista Social',                         13, 'A'),
	('NA', 'IVA No Alcanzado',                              15, 'B'),
	('MP', 'Monotributo Trabajador Independiente Promovido', 16, 'A')
) AS v (Codigo, Descripcion, CodigoArca, LetraFactura)
WHERE NOT EXISTS (SELECT 1 FROM CategoriaIVA c WHERE c.Codigo = v.Codigo AND c.IsDeleted = 0);
