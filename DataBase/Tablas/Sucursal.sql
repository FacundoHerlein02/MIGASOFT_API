USE MIGASOFT;
GO

CREATE TABLE Sucursal
(
	Id INT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(150) NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Sucursal_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Sucursal_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_Sucursal PRIMARY KEY (Id),

    CONSTRAINT CK_Sucursal_Codigo
    CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

    CONSTRAINT CK_Sucursal_Descripcion
    CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)
CREATE UNIQUE INDEX UX_Sucursal_Codigo
ON Sucursal(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Sucursal_Descripcion
ON Sucursal(Descripcion)
WHERE IsDeleted = 0;