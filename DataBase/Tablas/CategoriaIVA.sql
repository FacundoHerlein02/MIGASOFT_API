USE MIGASOFT;
GO

CREATE TABLE CategoriaIVA
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(2) NOT NULL,
    Descripcion VARCHAR(50) NOT NULL,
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
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)

CREATE UNIQUE INDEX UX_CategoriaIVA_Codigo
ON CategoriaIVA(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_CategoriaIVA_Descripcion
ON CategoriaIVA(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - catalogo de sistema: de la categoria del cliente va a depender la letra del comprobante.
   Codigo es interno: el codigo de ARCA de la condicion de IVA se agrega con la factura electronica.
   Fila por fila (por Codigo): se puede agregar una categoria y volver a correr el script.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO CategoriaIVA (Codigo, Descripcion, CreateUserId)
SELECT v.Codigo, v.Descripcion, @AuditUserId
FROM (VALUES
	('RI', 'Responsable Inscripto'),
	('MO', 'Monotributo'),
	('EX', 'Exento'),
	('CF', 'Consumidor Final')
) AS v (Codigo, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM CategoriaIVA c WHERE c.Codigo = v.Codigo AND c.IsDeleted = 0);
