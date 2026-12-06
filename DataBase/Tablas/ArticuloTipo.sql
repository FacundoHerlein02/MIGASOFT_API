USE MIGASOFT;
GO

/* Clasificacion del articulo. El Id es fijo (no IDENTITY) porque el dominio decide reglas
   segun el tipo (p. ej. un servicio nunca controla stock) y lo espeja en constantes. */
CREATE TABLE ArticuloTipo
(
	Id CHAR(1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ArticuloTipo_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ArticuloTipo_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_ArticuloTipo PRIMARY KEY (Id),

    CONSTRAINT FK_ArticuloTipo_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ArticuloTipo_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ArticuloTipo_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)
CREATE UNIQUE INDEX UX_ArticuloTipo_Descripcion
ON ArticuloTipo(Descripcion)
WHERE IsDeleted = 0;

/* ----------------------------------------------------------------------------
   SEEDS - los Id los usa el dominio: no cambiarlos
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM ArticuloTipo)
BEGIN
	INSERT INTO ArticuloTipo (Id, Descripcion, Activo, CreateUserId)
	VALUES
		('P', 'Producto',      1, @AuditUserId),
		('M', 'Materia prima', 1, @AuditUserId),
		('I', 'Insumo',        1, @AuditUserId),
		('S', 'Servicio',      1, @AuditUserId);
END
