USE MIGASOFT;
GO

/* Permisos que otorga cada grupo. La baja es logica: queda quien lo quito y cuando. */
CREATE TABLE GrupoPermiso
(
	Id INT IDENTITY(1,1) NOT NULL,
	GrupoId INT NOT NULL,
	PermisoId INT NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_GrupoPermiso_CreatedDate DEFAULT SYSUTCDATETIME(),
	IsDeleted BIT NOT NULL CONSTRAINT DF_GrupoPermiso_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_GrupoPermiso PRIMARY KEY (Id),

	CONSTRAINT FK_GrupoPermiso_Grupo
	FOREIGN KEY (GrupoId) REFERENCES Grupo(Id),

	CONSTRAINT FK_GrupoPermiso_Permiso
	FOREIGN KEY (PermisoId) REFERENCES Permiso(Id),

	CONSTRAINT FK_GrupoPermiso_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_GrupoPermiso_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id)
)

CREATE UNIQUE INDEX UX_GrupoPermiso_GrupoPermiso
ON GrupoPermiso(GrupoId, PermisoId)
WHERE IsDeleted = 0;

/* Soporte de la FK y de "que grupos otorgan este permiso". */
CREATE INDEX IX_GrupoPermiso_PermisoId
ON GrupoPermiso(PermisoId);

GO

/* ----------------------------------------------------------------------------
   SEEDS - ADMINISTRADORES recibe todos los permisos que todavia no tiene.
   Volver a correrlo despues de agregar permisos en el script de Permiso.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO GrupoPermiso (GrupoId, PermisoId, CreateUserId)
SELECT g.Id, p.Id, @AuditUserId
FROM Grupo g
CROSS JOIN Permiso p
WHERE g.Codigo = 'ADMINISTRADORES' AND g.IsDeleted = 0 AND p.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM GrupoPermiso gp WHERE gp.GrupoId = g.Id AND gp.PermisoId = p.Id AND gp.IsDeleted = 0);
