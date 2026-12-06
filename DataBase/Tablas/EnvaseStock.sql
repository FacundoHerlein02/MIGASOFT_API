USE MIGASOFT;
GO

CREATE TABLE EnvaseStock
(
	Id INT IDENTITY(1,1) NOT NULL,
	SucursalId INT NOT NULL,
	EnvaseId INT NOT NULL,
	Stock INT NOT NULL CONSTRAINT DF_EnvaseStock_Stock DEFAULT 0,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EnvaseStock_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_EnvaseStock PRIMARY KEY (Id),

    CONSTRAINT FK_EnvaseStock_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_EnvaseStock_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_EnvaseStock_Sucursal
    FOREIGN KEY (SucursalId)
    REFERENCES Sucursal(Id),
	CONSTRAINT FK_EnvaseStock_Envase
    FOREIGN KEY (EnvaseId)
    REFERENCES Envase(Id),
    --Solo 1 vez por sucursal
    CONSTRAINT UQ_EnvaseStock_Sucursal_Envase UNIQUE (SucursalId, EnvaseId),
    CONSTRAINT CK_EnvaseStock_Stock CHECK (Stock >= 0)
)

CREATE INDEX IX_EnvaseStock_EnvaseId
ON EnvaseStock(EnvaseId);