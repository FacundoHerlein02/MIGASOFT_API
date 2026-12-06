USE MIGASOFT;
GO

CREATE TABLE EnvaseKardex
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteId INT NULL,
	EnvaseId INT NOT NULL,
	SucursalId INT NOT NULL,
	TipoMovimientoId CHAR(1) NOT NULL,
	FechaMovimiento DATETIME2(3) NOT NULL,
	Cantidad INT NOT NULL,	
	Observaciones VARCHAR(255),
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EnvaseKardex_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_EnvaseKardex PRIMARY KEY (Id),

	CONSTRAINT FK_EnvaseKardex_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_EnvaseKardex_Cliente
	FOREIGN KEY (ClienteId)
	REFERENCES Cliente(Id),
	CONSTRAINT FK_EnvaseKardex_Envase
    FOREIGN KEY (EnvaseId)
    REFERENCES Envase(Id),
	CONSTRAINT FK_EnvaseKardex_Sucursal
    FOREIGN KEY (SucursalId)
    REFERENCES Sucursal(Id),
	CONSTRAINT FK_EnvaseKardex_TipoMov
        FOREIGN KEY (TipoMovimientoId) REFERENCES EnvaseKardexTipoMov(Id),        
    --No permitir cantidades en cero en el Kardex
    CONSTRAINT CK_EnvaseKardex_Cantidad CHECK (Cantidad > 0)
)
CREATE INDEX IX_EnvaseKardex_TipoMovimientoId
ON EnvaseKardex(TipoMovimientoId);

CREATE INDEX IX_EnvaseKardex_ClienteId_FechaMovimiento
ON EnvaseKardex(ClienteId, FechaMovimiento DESC)
INCLUDE (EnvaseId, SucursalId, TipoMovimientoId, Cantidad);

CREATE INDEX IX_EnvaseKardex_EnvaseId_FechaMovimiento
ON EnvaseKardex(EnvaseId, FechaMovimiento DESC)
INCLUDE (ClienteId, SucursalId, TipoMovimientoId, Cantidad);

CREATE INDEX IX_EnvaseKardex_SucursalId_FechaMovimiento
ON EnvaseKardex(SucursalId, FechaMovimiento DESC)
INCLUDE (ClienteId, EnvaseId, TipoMovimientoId, Cantidad);