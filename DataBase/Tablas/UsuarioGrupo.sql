USE MIGASOFT;
GO

/* Grupos a los que pertenece cada usuario. La baja es logica: queda quien lo saco y cuando. */
CREATE TABLE UsuarioGrupo
(
	Id INT IDENTITY(1,1) NOT NULL,
	UsuarioId INT NOT NULL,
	GrupoId INT NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UsuarioGrupo_CreatedDate DEFAULT SYSUTCDATETIME(),
	IsDeleted BIT NOT NULL CONSTRAINT DF_UsuarioGrupo_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_UsuarioGrupo PRIMARY KEY (Id),

	CONSTRAINT FK_UsuarioGrupo_Usuario
	FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioGrupo_Grupo
	FOREIGN KEY (GrupoId) REFERENCES Grupo(Id),

	CONSTRAINT FK_UsuarioGrupo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioGrupo_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)

CREATE UNIQUE INDEX UX_UsuarioGrupo_UsuarioGrupo
ON UsuarioGrupo(UsuarioId, GrupoId)
WHERE IsDeleted = 0;

/* Soporte de la FK y de "que usuarios tiene este grupo". */
CREATE INDEX IX_UsuarioGrupo_GrupoId
ON UsuarioGrupo(GrupoId);
