USE MIGASOFT;
GO

CREATE TABLE EnvaseStock
(
	Id INT IDENTITY PRIMARY KEY NOT NULL,
	IdSucursal INT NOT NULL,
	IdEnvase INT NOT NULL,
	Stock INT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_EnvaseStock_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
    UpdatedDate DATETIME2(3) NULL,
	CONSTRAINT FK_EnvaseStock_Sucursal
    FOREIGN KEY (IdSucursal)
    REFERENCES Sucursal(Id),
	CONSTRAINT FK_EnvaseStock_Envase
    FOREIGN KEY (IdEnvase)
    REFERENCES Envase(Id),
    --Solo 1 vez por sucursal
    CONSTRAINT UQ_Envase_Sucursal UNIQUE (IdEnvase,IdSucursal),
    CONSTRAINT CK_EnvaseStock_Stock CHECK (Stock >= 0)
)