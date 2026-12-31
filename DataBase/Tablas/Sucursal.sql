USE MIGASOFT;
GO

CREATE TABLE Sucursal
(
	Id INT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(150) NOT NULL,
	/* Prefijo de la numeracion interna: lo usan todos los tipos de documento de la sucursal,
	   cada tipo con su propio contador. Se carga una vez y no se cambia despues de usarlo. */
	Prefijo VARCHAR(10) NOT NULL,
	/* Punto de venta de ARCA con el que factura. Varias sucursales pueden usar el mismo y compartir su
	   numeracion. NULL = la sucursal no factura. */
	PuntoVentaId INT NULL,
	/* Cliente al que se cargan sus ventas a quien no da sus datos. Varias sucursales pueden compartirlo. Que
	   este marcado como consumidor final y activo lo valida el caso de uso. NULL = no vende sin cliente. */
	ClienteConsumidorFinalId INT NULL,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Sucursal_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Sucursal_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_Sucursal PRIMARY KEY (Id),

    CONSTRAINT FK_Sucursal_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Sucursal_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Sucursal_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Sucursal_PuntoVenta
    FOREIGN KEY (PuntoVentaId) REFERENCES PuntoVenta(Id),

    CONSTRAINT FK_Sucursal_ClienteConsumidorFinal
    FOREIGN KEY (ClienteConsumidorFinalId) REFERENCES Cliente(Id),

    CONSTRAINT CK_Sucursal_Codigo
    CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

    CONSTRAINT CK_Sucursal_Descripcion
    CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

    CONSTRAINT CK_Sucursal_Prefijo
    CHECK (LEN(LTRIM(RTRIM(Prefijo))) > 0)
)
CREATE UNIQUE INDEX UX_Sucursal_Codigo
ON Sucursal(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Sucursal_Descripcion
ON Sucursal(Descripcion)
WHERE IsDeleted = 0;

/* Sin filtro de IsDeleted: los documentos de una sucursal dada de baja siguen existiendo,
   asi que su prefijo no se puede reutilizar nunca. */
CREATE UNIQUE INDEX UX_Sucursal_Prefijo
ON Sucursal(Prefijo);