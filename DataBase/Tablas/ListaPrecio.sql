USE MIGASOFT;
GO

CREATE TABLE ListaPrecio
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,   
    MonedaId INTEGER NOT NULL,
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ListaPrecio_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ListaPrecio_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,
    -- Concurrencia optimista: SQL Server la cambia sola en cada UPDATE de la fila.
    RowVersion ROWVERSION NOT NULL,
    
    CONSTRAINT PK_ListaPrecio PRIMARY KEY (Id),

    CONSTRAINT FK_ListaPrecio_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecio_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecio_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecio_Moneda
        FOREIGN KEY (MonedaId) REFERENCES Moneda(Id)

)

CREATE UNIQUE INDEX UX_ListaPrecio_Codigo
ON ListaPrecio(Codigo)
WHERE IsDeleted = 0;

CREATE INDEX IX_ListaPrecio_MonedaId
ON ListaPrecio(MonedaId);
