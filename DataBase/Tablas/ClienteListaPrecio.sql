USE MIGASOFT;
GO

CREATE TABLE ClienteListaPrecio
(
	Id INT IDENTITY(1,1) NOT NULL,
    ListaPrecioId INTEGER NOT NULL,
    ClienteId INTEGER NOT NULL,	
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteListaPrecio_CreatedDate DEFAULT SYSUTCDATETIME(), 
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_ClienteListaPrecio_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_ClienteListaPrecio PRIMARY KEY (Id),

    CONSTRAINT FK_ClienteListaPrecio_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ClienteListaPrecio_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ClienteListaPrecio_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ClienteListaPrecio_Cliente
    FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
    CONSTRAINT FK_ClienteListaPrecio_ListaPrecio
    FOREIGN KEY (ListaPrecioId) REFERENCES ListaPrecio(Id)
)

CREATE INDEX IX_ClienteListaPrecio_ListaPrecioId
ON ClienteListaPrecio(ListaPrecioId);

CREATE UNIQUE INDEX UX_ClienteListaPrecio_Cliente_Lista
ON ClienteListaPrecio(ClienteId, ListaPrecioId)
WHERE IsDeleted = 0;