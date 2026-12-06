USE MIGASOFT;
GO

CREATE TABLE EnvaseKardexTipoMov
(
	Id CHAR(1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	Impacto CHAR(1) NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EnvaseKardexTipoMov_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_EnvaseKardexTipoMov_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_EnvaseKardexTipoMov PRIMARY KEY (Id),

	CONSTRAINT FK_EnvaseKardexTipoMov_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_EnvaseKardexTipoMov_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_EnvaseKardexTipoMov_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_EnvaseKardexTipoMov_Impacto
    CHECK (Impacto IN ('S', 'R')) --SUMA RESTA
)

CREATE UNIQUE INDEX UX_EnvaseKardexTipoMov_Descripcion
ON EnvaseKardexTipoMov(Descripcion)
WHERE IsDeleted = 0;
