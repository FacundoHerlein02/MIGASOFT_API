USE MIGASOFT;
GO

CREATE TABLE Moneda
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(3) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Moneda_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Moneda_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_Moneda PRIMARY KEY (Id),

    CONSTRAINT FK_Moneda_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Moneda_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Moneda_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)

CREATE UNIQUE INDEX UX_Moneda_Codigo
ON Moneda(Codigo)
WHERE IsDeleted = 0;