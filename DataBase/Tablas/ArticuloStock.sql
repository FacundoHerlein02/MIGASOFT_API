USE MIGASOFT;
GO

/* Stock actual de cada articulo en cada sucursal, en la unidad base del articulo.
   Contador con UPDATE atomico: sin RowVersion. Solo para articulos con ControlaStock = 1. */
CREATE TABLE ArticuloStock
(
	Id INT IDENTITY(1,1) NOT NULL,
	SucursalId INT NOT NULL,
	ArticuloId INT NOT NULL,
	/* DECIMAL: un articulo por peso tiene stock fraccionario (12,5 KG). Escala igual que ComprobanteDetalle.Cantidad. */
	Stock DECIMAL(18,4) NOT NULL CONSTRAINT DF_ArticuloStock_Stock DEFAULT 0,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ArticuloStock_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_ArticuloStock PRIMARY KEY (Id),

	CONSTRAINT FK_ArticuloStock_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ArticuloStock_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ArticuloStock_Sucursal
	FOREIGN KEY (SucursalId) REFERENCES Sucursal(Id),
	CONSTRAINT FK_ArticuloStock_Articulo
	FOREIGN KEY (ArticuloId) REFERENCES Articulo(Id),

	/* Una sola fila por articulo y sucursal. */
	CONSTRAINT UQ_ArticuloStock_Sucursal_Articulo UNIQUE (SucursalId, ArticuloId),

	/* No se permite stock negativo. */
	CONSTRAINT CK_ArticuloStock_Stock CHECK (Stock >= 0)
)

CREATE INDEX IX_ArticuloStock_ArticuloId
ON ArticuloStock(ArticuloId);
