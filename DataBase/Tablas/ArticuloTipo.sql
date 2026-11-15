USE MIGASOFT;
GO

CREATE TABLE ArticuloTipo
(
	Id INT IDENTITY(1,1) NOT NULL,    
	Descripcion VARCHAR(50) NOT NULL,  
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ArticuloTipo_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ArticuloTipo_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_ArticuloTipo PRIMARY KEY (Id)
)
CREATE UNIQUE INDEX UX_ArticuloTipo_Descripcion
ON ArticuloTipo(Descripcion)
WHERE IsDeleted = 0;