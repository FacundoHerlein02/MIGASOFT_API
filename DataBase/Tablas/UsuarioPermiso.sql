USE MIGASOFT;
GO

/* Excepciones individuales a los permisos de los grupos.
   Permiso efectivo = los de sus grupos + los que se le permiten aca - los que se le deniegan aca (el denegar gana). */
CREATE TABLE UsuarioPermiso
(
	Id INT IDENTITY(1,1) NOT NULL,
	UsuarioId INT NOT NULL,
	PermisoId INT NOT NULL,
	/* 1 = se le permite aunque ningun grupo se lo de; 0 = se le deniega aunque un grupo se lo de. */
	Permitido BIT NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UsuarioPermiso_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_UsuarioPermiso_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_UsuarioPermiso PRIMARY KEY (Id),

	CONSTRAINT FK_UsuarioPermiso_Usuario
	FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioPermiso_Permiso
	FOREIGN KEY (PermisoId) REFERENCES Permiso(Id),

	CONSTRAINT FK_UsuarioPermiso_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioPermiso_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioPermiso_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)

/* Una sola excepcion vigente por usuario y permiso: pasar de permitir a denegar es modificarla. */
CREATE UNIQUE INDEX UX_UsuarioPermiso_UsuarioPermiso
ON UsuarioPermiso(UsuarioId, PermisoId)
WHERE IsDeleted = 0;

CREATE INDEX IX_UsuarioPermiso_PermisoId
ON UsuarioPermiso(PermisoId);
