USE MIGASOFT;
GO

CREATE TABLE Envase
(
	Id INT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Envase_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Envase_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,
    -- Concurrencia optimista: SQL Server la cambia sola en cada UPDATE de la fila.
    RowVersion ROWVERSION NOT NULL,

	CONSTRAINT PK_Envase PRIMARY KEY (Id),

	CONSTRAINT FK_Envase_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Envase_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Envase_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Envase_Codigo CHECK (LEN(TRIM(Codigo)) > 0)
)

CREATE UNIQUE INDEX UX_Envase_Codigo
ON Envase(Codigo)
WHERE IsDeleted = 0;