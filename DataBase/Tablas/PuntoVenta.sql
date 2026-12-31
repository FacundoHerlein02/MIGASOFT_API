USE MIGASOFT;
GO

/* Puntos de venta habilitados en ARCA. Numeran los comprobantes fiscales, por tipo de comprobante.
   Que sucursal usa cada uno lo dice Sucursal.PuntoVentaId: varias pueden compartir el mismo. */
CREATE TABLE PuntoVenta
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* El numero dado de alta en ARCA. No cambia: numera los comprobantes ya emitidos. */
	Numero SMALLINT NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_PuntoVenta_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_PuntoVenta_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_PuntoVenta_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_PuntoVenta PRIMARY KEY (Id),

	CONSTRAINT FK_PuntoVenta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PuntoVenta_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_PuntoVenta_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	/* Mismo rango que Documento.PuntoVenta y SecuenciaNumerica.PuntoVenta. */
	CONSTRAINT CK_PuntoVenta_Numero
	CHECK (Numero >= 1 AND Numero <= 9999),

	CONSTRAINT CK_PuntoVenta_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

/* Sin filtro de IsDeleted: ARCA no deja volver a usar un punto de venta dado de baja. */
CREATE UNIQUE INDEX UX_PuntoVenta_Numero
ON PuntoVenta(Numero);
