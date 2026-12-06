USE MIGASOFT;
GO

CREATE TABLE ArticuloCodigo
(
	Id INT IDENTITY(1,1) NOT NULL,
    ArticuloId INTEGER NOT NULL,
	Codigo VARCHAR(100) NOT NULL,
    EsInterno BIT NOT NULL,
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ArticuloCodigo_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ArticuloCodigo_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_ArticuloCodigo PRIMARY KEY (Id),

    CONSTRAINT FK_ArticuloCodigo_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ArticuloCodigo_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ArticuloCodigo_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ArticuloCodigo_Articulo
        FOREIGN KEY (ArticuloId) REFERENCES Articulo(Id)
)

CREATE UNIQUE INDEX UX_ArticuloCodigo_Codigo
ON ArticuloCodigo(Codigo)
WHERE IsDeleted = 0;

CREATE INDEX IX_ArticuloCodigo_ArticuloId
ON ArticuloCodigo(ArticuloId);

