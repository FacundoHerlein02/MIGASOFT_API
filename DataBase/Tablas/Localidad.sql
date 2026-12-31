USE MIGASOFT;
GO

CREATE TABLE Localidad
(
	Id INT IDENTITY(1,1) NOT NULL,
	ProvinciaId INT NOT NULL,
	/* CI_AI: la comparacion ignora las tildes, asi el indice unico atrapa
	   el mismo nombre tipeado con y sin acento. */
	Nombre VARCHAR(80) COLLATE Modern_Spanish_CI_AI NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Localidad_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Localidad_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Localidad_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_Localidad PRIMARY KEY (Id),

	CONSTRAINT FK_Localidad_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Localidad_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Localidad_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Localidad_Provincia
	FOREIGN KEY (ProvinciaId) REFERENCES Provincia(Id),

	CONSTRAINT CK_Localidad_Nombre
	CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0)
)

/* Una localidad no se repite dentro de la misma provincia.
   El indice arranca por ProvinciaId, asi que ademas sirve para la FK. */
CREATE UNIQUE INDEX UX_Localidad_Provincia_Nombre
ON Localidad(ProvinciaId, Nombre)
WHERE IsDeleted = 0;

GO

/* Sin seeds: las carga el usuario desde el ABM de localidades. */