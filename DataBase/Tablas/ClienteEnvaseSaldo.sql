USE MIGASOFT;
GO

CREATE TABLE ClienteEnvaseSaldo
(
    Id INT IDENTITY NOT NULL,
    ClienteId INT NOT NULL,
    EnvaseId INT NOT NULL,
    CantidadPrestada INT NOT NULL CONSTRAINT DF_ClienteEnvaseSaldo_Cantidad DEFAULT 0, -- Lo que te debe actualmente
    CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteEnvaseSaldo_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_ClienteEnvaseSaldo PRIMARY KEY (Id),

    CONSTRAINT FK_ClienteEnvaseSaldo_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ClienteEnvaseSaldo_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_ClienteEnvaseSaldo_Cliente FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
    CONSTRAINT FK_ClienteEnvaseSaldo_Envase FOREIGN KEY (EnvaseId) REFERENCES Envase(Id),
    CONSTRAINT UQ_ClienteEnvaseSaldo_Cliente_Envase UNIQUE (ClienteId, EnvaseId), -- Un solo registro por cliente/envase
	CONSTRAINT CK_ClienteEnvaseSaldo_CantidadPrestada CHECK (CantidadPrestada >= 0)
)
CREATE INDEX IX_ClienteEnvaseSaldo_EnvaseId
ON ClienteEnvaseSaldo(EnvaseId);