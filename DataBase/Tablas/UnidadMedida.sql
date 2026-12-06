USE MIGASOFT;
GO

CREATE TABLE UnidadMedida
(
	Id INT IDENTITY(1,1) NOT NULL,
    Descripcion VARCHAR(50) NOT NULL,
    Simbolo VARCHAR(10) NOT NULL,
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UnidadMedida_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_UnidadMedida_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_UnidadMedida PRIMARY KEY (Id),

    CONSTRAINT FK_UnidadMedida_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_UnidadMedida_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_UnidadMedida_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)
CREATE UNIQUE INDEX UX_UnidadMedida_Simbolo
ON UnidadMedida(Simbolo)
WHERE IsDeleted = 0;

/* ----------------------------------------------------------------------------
   SEEDS - unidades de una panaderia: venta por unidad o por peso, y materias primas
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM UnidadMedida)
BEGIN
	INSERT INTO UnidadMedida (Descripcion, Simbolo, Activo, CreateUserId)
	VALUES
		('Unidad',     'UN', 1, @AuditUserId),
		('Kilogramo',  'KG', 1, @AuditUserId),
		('Gramo',      'G',  1, @AuditUserId),
		('Litro',      'L',  1, @AuditUserId),
		('Mililitro',  'ML', 1, @AuditUserId);
END