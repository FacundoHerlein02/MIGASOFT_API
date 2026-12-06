USE MIGASOFT;
GO

CREATE TABLE SecuenciaNumerica
(
	Id INT IDENTITY(1,1) NOT NULL,
	ObjetoId SMALLINT NOT NULL,
	/* Solo para series fiscales: que tipo de comprobante numera. */
	TipoComprobanteId INT NULL,
	/* NULL = serie compartida por todas las sucursales (fiscal).
	   NOT NULL = serie propia de una sucursal (interna). */
	SucursalId INT NULL,
	Anio SMALLINT NOT NULL CONSTRAINT DF_SecuenciaNumerica_Anio DEFAULT 0,
	/* Fiscal: numero de punto de venta de ARCA. Interno: NULL. */
	PuntoVenta SMALLINT NULL,
	/* Interno: prefijo de numeracion. Fiscal: NULL. */
	Prefijo VARCHAR(10) NULL,
	UltimoNumero BIGINT NOT NULL CONSTRAINT DF_SecuenciaNumerica_UltimoNumero DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_SecuenciaNumerica_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SecuenciaNumerica_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_SecuenciaNumerica_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_SecuenciaNumerica PRIMARY KEY (Id),

	CONSTRAINT FK_SecuenciaNumerica_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_SecuenciaNumerica_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_SecuenciaNumerica_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_SecuenciaNumerica_Objeto
	FOREIGN KEY (ObjetoId) REFERENCES SecuenciaObjeto(Id),

	CONSTRAINT FK_SecuenciaNumerica_TipoComprobante
	FOREIGN KEY (TipoComprobanteId) REFERENCES TipoComprobante(Id),

	CONSTRAINT FK_SecuenciaNumerica_Sucursal
	FOREIGN KEY (SucursalId) REFERENCES Sucursal(Id),

	CONSTRAINT CK_SecuenciaNumerica_UltimoNumero
	CHECK (UltimoNumero >= 0),


	/* Fiscal o interna, nunca las dos. */
	CONSTRAINT CK_SecuenciaNumerica_FiscalOInterna
	CHECK (
		(PuntoVenta IS NULL AND Prefijo IS NOT NULL)
		OR
		(PuntoVenta IS NOT NULL AND Prefijo IS NULL)
	),

	CONSTRAINT CK_SecuenciaNumerica_PuntoVenta
	CHECK (PuntoVenta IS NULL OR (PuntoVenta >= 1 AND PuntoVenta <= 9999)),

	CONSTRAINT CK_SecuenciaNumerica_Prefijo
	CHECK (Prefijo IS NULL OR LEN(LTRIM(RTRIM(Prefijo))) > 0),

	/* El punto de venta exige tipo de comprobante. Al reves no:
	   una serie interna tambien puede estar atada a un tipo. */
	CONSTRAINT CK_SecuenciaNumerica_TipoConPuntoVenta
	CHECK (PuntoVenta IS NULL OR TipoComprobanteId IS NOT NULL),

	/* Fiscal = alcance global; interna = alcance de sucursal. */
	CONSTRAINT CK_SecuenciaNumerica_SucursalConPrefijo  
	CHECK (
		(SucursalId IS NULL AND Prefijo IS NULL)
		OR
		(SucursalId IS NOT NULL AND Prefijo IS NOT NULL)
	),

	/* La numeracion fiscal nunca se corta por anio. */
	CONSTRAINT CK_SecuenciaNumerica_AnioFiscal
	CHECK (Prefijo IS NOT NULL OR Anio = 0)
)

/* Una serie no se repite. Los NULL de SucursalId, TipoComprobanteId y PuntoVenta
   cuentan como valor, asi que la serie fiscal global queda unica. */
CREATE UNIQUE INDEX UX_SecuenciaNumerica_Serie
ON SecuenciaNumerica(ObjetoId, SucursalId, Anio, TipoComprobanteId, PuntoVenta, Prefijo)
WHERE IsDeleted = 0;