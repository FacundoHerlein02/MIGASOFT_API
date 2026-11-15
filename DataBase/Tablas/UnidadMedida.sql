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

    CONSTRAINT PK_UnidadMedida PRIMARY KEY (Id)
)
CREATE UNIQUE INDEX UX_UnidadMedida_Simbolo
ON UnidadMedida(Simbolo)
WHERE IsDeleted = 0;