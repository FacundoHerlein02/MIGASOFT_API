USE MIGASOFT;
GO

CREATE TABLE EnvaseKardex
(
	Id INT IDENTITY PRIMARY KEY NOT NULL,
	IdCliente INT NULL,
	IdEnvase INT NOT NULL,
	IdSucursal INT NOT NULL,
	IdTipoMovimiento CHAR(1) NOT NULL,
	FechaMovimiento datetime NOT NULL,
	Cantidad INT NOT NULL,	
	Observaciones VARCHAR(255),
	CreateUserId INT NOT NULL,
	CreatedDate datetime2(3) NOT NULL CONSTRAINT DF_EnvaseKardex_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT,
	UpdatedDate datetime2(3),

	CONSTRAINT FK_EnvaseKardex_Cliente
	FOREIGN KEY (IdCliente)
	REFERENCES Cliente(Id),
	CONSTRAINT FK_EnvaseKardex_Envase
    FOREIGN KEY (IdEnvase)
    REFERENCES Envase(Id),
	CONSTRAINT FK_EnvaseKardex_Sucursal
    FOREIGN KEY (IdSucursal)
    REFERENCES Sucursal(Id),
	CONSTRAINT FK_EnvaseKardex_TipoMov
        FOREIGN KEY (IdTipoMovimiento) REFERENCES EnvaseKardexTipoMov(Id),        
    --No permitir cantidades en cero en el Kardex
    CONSTRAINT CK_KardexEnvase_Cantidad CHECK (Cantidad > 0)
)