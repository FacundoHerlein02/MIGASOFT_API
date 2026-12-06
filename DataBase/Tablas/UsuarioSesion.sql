USE MIGASOFT;
GO

/* Sesiones abiertas: un refresh token por fila. El token en claro nunca se guarda, solo su hash.
   Cada renovacion marca el token usado e inserta uno nuevo de la misma familia. Si llega un token ya usado
   (lo robaron y lo reusan), se revoca la familia entera y el usuario tiene que volver a iniciar sesion. */
CREATE TABLE UsuarioSesion
(
	Id BIGINT IDENTITY(1,1) NOT NULL,
	UsuarioId INT NOT NULL,
	/* SHA-256 del refresh token. */
	RefreshTokenHash BINARY(32) NOT NULL,
	/* Comun a todas las renovaciones de un mismo inicio de sesion. */
	FamiliaId UNIQUEIDENTIFIER NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UsuarioSesion_CreatedDate DEFAULT SYSUTCDATETIME(),
	ExpiraDateUtc DATETIME2(3) NOT NULL,
	/* Se completa al rotarlo: un token usado no vuelve a servir. */
	UsadoDateUtc DATETIME2(3) NULL,
	RevocadoDateUtc DATETIME2(3) NULL,
	/* LOGOUT = cerro la sesion; REUSO = llego un token ya usado;
	   SEGURIDAD = cambio de clave, reseteo, baja o cierre de todas las sesiones. */
	MotivoRevocacion VARCHAR(20) NULL,
	/* Desde donde se abrio: IPv6 entra en 45 caracteres. */
	Ip VARCHAR(45) NULL,
	/* Aplicacion y version que la abrio (p. ej. "MIGASOFT.App 1.4.0"). */
	Cliente VARCHAR(100) NULL,

	CONSTRAINT PK_UsuarioSesion PRIMARY KEY (Id),

	CONSTRAINT FK_UsuarioSesion_Usuario
	FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),

	CONSTRAINT CK_UsuarioSesion_Expira
	CHECK (ExpiraDateUtc > CreatedDateUtc),

	CONSTRAINT CK_UsuarioSesion_MotivoRevocacion
	CHECK (MotivoRevocacion IS NULL OR MotivoRevocacion IN ('LOGOUT', 'REUSO', 'SEGURIDAD')),

	/* Revocada siempre con motivo, y motivo solo si esta revocada. */
	CONSTRAINT CK_UsuarioSesion_Revocacion
	CHECK ((RevocadoDateUtc IS NULL AND MotivoRevocacion IS NULL)
		OR (RevocadoDateUtc IS NOT NULL AND MotivoRevocacion IS NOT NULL))
)

CREATE UNIQUE INDEX UX_UsuarioSesion_RefreshTokenHash
ON UsuarioSesion(RefreshTokenHash);

/* Revocar una familia entera (reuso de un token). */
CREATE INDEX IX_UsuarioSesion_FamiliaId
ON UsuarioSesion(FamiliaId);

/* Sesiones vigentes de un usuario (cerrar todas, listar las abiertas). */
CREATE INDEX IX_UsuarioSesion_UsuarioId
ON UsuarioSesion(UsuarioId)
WHERE UsadoDateUtc IS NULL AND RevocadoDateUtc IS NULL;
