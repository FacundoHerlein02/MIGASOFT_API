USE MIGASOFT;
GO

/* Grupos de usuarios (roles): cada uno otorga un conjunto de permisos. Se administran desde la pantalla. */
CREATE TABLE Grupo
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Clave estable para los scripts (p. ej. ADMINISTRADORES): el Nombre se puede cambiar desde la pantalla. */
	Codigo VARCHAR(30) NOT NULL,
	Nombre VARCHAR(60) NOT NULL,
	Descripcion VARCHAR(200) NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Grupo_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Grupo_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Grupo_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,
	RowVersion ROWVERSION NOT NULL,

	CONSTRAINT PK_Grupo PRIMARY KEY (Id),

	CONSTRAINT FK_Grupo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Grupo_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Grupo_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Grupo_Codigo
	CHECK (LEN(Codigo) > 0 AND Codigo NOT LIKE '% %'),

	CONSTRAINT CK_Grupo_Nombre
	CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0)
)

CREATE UNIQUE INDEX UX_Grupo_Codigo
ON Grupo(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Grupo_Nombre
ON Grupo(Nombre)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - el grupo de administradores. Recibe todos los permisos en la semilla de GrupoPermiso.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO Grupo (Codigo, Nombre, Descripcion, CreateUserId)
SELECT 'ADMINISTRADORES', 'Administradores', 'Acceso a todo el sistema', @AuditUserId
WHERE NOT EXISTS (SELECT 1 FROM Grupo WHERE Codigo = 'ADMINISTRADORES' AND IsDeleted = 0);
