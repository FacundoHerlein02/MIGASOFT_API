USE MIGASOFT;
GO

CREATE TABLE ClienteEnvaseSaldo
(
    Id INT IDENTITY PRIMARY KEY NOT NULL,
    IdCliente INT NOT NULL,
    IdEnvase INT NOT NULL,
    CantidadPrestada INT NOT NULL CONSTRAINT DF_Saldo_Cantidad DEFAULT 0, -- Lo que te debe actualmente
    UpdatedUserId INT NOT NULL,
    UpdatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_Saldo_Updated DEFAULT SYSUTCDATETIME(),    
    CONSTRAINT FK_ClienteEnvaseSaldo_Cliente FOREIGN KEY (IdCliente) REFERENCES Cliente(Id),
    CONSTRAINT FK_ClienteEnvaseSaldo_Envase FOREIGN KEY (IdEnvase) REFERENCES Envase(Id),
    CONSTRAINT UQ_Cliente_Envase UNIQUE (IdCliente, IdEnvase), -- Un solo registro por cliente/envase
	CONSTRAINT CK_ClienteEnvaseSaldo_CantidadPrestada CHECK (CantidadPrestada >= 0)
)
