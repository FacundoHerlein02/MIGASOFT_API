USE MIGASOFT;
GO

CREATE TABLE ListaPrecio
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,   
    MonedaId INTEGER NOT NULL,
    Activo BIT NOT NULL,
    /* La lista general de su moneda: da el precio al cliente sin lista y al articulo que no esta en la lista elegida. */
    EsPredeterminada BIT NOT NULL CONSTRAINT DF_ListaPrecio_EsPredeterminada DEFAULT 0,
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
        FOREIGN KEY (MonedaId) REFERENCES Moneda(Id),

    CONSTRAINT CK_ListaPrecio_PredeterminadaActiva
        CHECK (EsPredeterminada = 0 OR Activo = 1)

)

CREATE UNIQUE INDEX UX_ListaPrecio_Codigo
ON ListaPrecio(Codigo)
WHERE IsDeleted = 0;

/* Una sola predeterminada vigente por moneda. */
CREATE UNIQUE INDEX UX_ListaPrecio_Moneda_Predeterminada
ON ListaPrecio(MonedaId)
WHERE EsPredeterminada = 1 AND IsDeleted = 0;

CREATE INDEX IX_ListaPrecio_MonedaId
ON ListaPrecio(MonedaId);
