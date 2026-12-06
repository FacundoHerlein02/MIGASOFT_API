USE MIGASOFT;
GO

CREATE TABLE ListaPrecioDetalle
(
	Id INT IDENTITY(1,1) NOT NULL,
    ListaPrecioId INTEGER NOT NULL,
    ArticuloId INTEGER NOT NULL,
    Precio DECIMAL(18,4) NOT NULL,	
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ListaPrecioDetalle_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ListaPrecioDetalle_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,
    -- Concurrencia optimista: SQL Server la cambia sola en cada UPDATE de la fila.
    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT PK_ListaPrecioDetalle PRIMARY KEY (Id),

    CONSTRAINT FK_ListaPrecioDetalle_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecioDetalle_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecioDetalle_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ListaPrecioDetalle_ListaPrecio
        FOREIGN KEY (ListaPrecioId) REFERENCES ListaPrecio(Id),

    CONSTRAINT FK_ListaPrecioDetalle_Articulo
        FOREIGN KEY (ArticuloId) REFERENCES Articulo(Id),

    CONSTRAINT CK_ListaPrecioDetalle_Precio
        CHECK (Precio >= 0)
)

CREATE UNIQUE INDEX UX_ListaPrecioDetalle_Lista_Articulo
ON ListaPrecioDetalle(ListaPrecioId, ArticuloId)
WHERE IsDeleted = 0;

CREATE INDEX IX_ListaPrecioDetalle_ArticuloId
ON ListaPrecioDetalle(ArticuloId);