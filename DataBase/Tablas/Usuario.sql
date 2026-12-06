USE MIGASOFT;
GO

/* Usuarios del sistema: personas reales con su login.
   El Id 1 es SISTEMA: autor de las semillas de los scripts. Nunca tiene clave ni inicia sesion.
   Todas las columnas de auditoria de la base (CreateUserId, UpdatedUserId, ...) tienen FK a esta tabla. */
CREATE TABLE Usuario
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Login. Unico para siempre, aunque el usuario se de de baja: asi un nombre nunca apunta a dos personas. */
	NombreUsuario VARCHAR(30) NOT NULL,
	Nombre VARCHAR(60) NOT NULL,
	Apellido VARCHAR(60) NOT NULL,
	Email VARCHAR(150) NULL,
	/* Hash de la clave (PBKDF2, con su sal y sus iteraciones adentro). La clave nunca se guarda.
	   NULL = no puede iniciar sesion (SISTEMA, o un alta que todavia no tiene clave asignada). */
	ClaveHash VARCHAR(256) NULL,
	/* Clave temporal (alta o reseteo por un administrador): la tiene que cambiar en el proximo ingreso. */
	DebeCambiarClave BIT NOT NULL CONSTRAINT DF_Usuario_DebeCambiarClave DEFAULT 1,
	ClaveCambiadaDateUtc DATETIME2(3) NULL,
	/* Bloqueo temporal por intentos fallidos: se reinicia con un ingreso correcto. */
	IntentosFallidos INT NOT NULL CONSTRAINT DF_Usuario_IntentosFallidos DEFAULT 0,
	BloqueadoHastaDateUtc DATETIME2(3) NULL,
	UltimoIngresoDateUtc DATETIME2(3) NULL,
	/* Cambia con todo evento de seguridad (cambio o reseteo de clave, baja, cierre de sesiones).
	   Va copiado dentro del token: si no coincide con este, el token ya no sirve. */
	SecurityStamp UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Usuario_SecurityStamp DEFAULT NEWID(),
	EsSistema BIT NOT NULL CONSTRAINT DF_Usuario_EsSistema DEFAULT 0,
	Activo BIT NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Usuario_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Usuario_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,
	RowVersion ROWVERSION NOT NULL,

	CONSTRAINT PK_Usuario PRIMARY KEY (Id),

	CONSTRAINT FK_Usuario_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Usuario_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Usuario_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	/* Sin espacios: un login con espacios al final se confunde con otro al tipearlo. */
	CONSTRAINT CK_Usuario_NombreUsuario
	CHECK (LEN(NombreUsuario) > 0 AND NombreUsuario NOT LIKE '% %'),

	CONSTRAINT CK_Usuario_Nombre
	CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),

	CONSTRAINT CK_Usuario_Apellido
	CHECK (LEN(LTRIM(RTRIM(Apellido))) > 0),

	CONSTRAINT CK_Usuario_IntentosFallidos
	CHECK (IntentosFallidos >= 0),

	CONSTRAINT CK_Usuario_SistemaSinClave
	CHECK (EsSistema = 0 OR ClaveHash IS NULL)
)

/* Sin filtro de IsDeleted: el nombre de un usuario dado de baja no se reutiliza nunca. */
CREATE UNIQUE INDEX UX_Usuario_NombreUsuario
ON Usuario(NombreUsuario);

CREATE UNIQUE INDEX UX_Usuario_Email
ON Usuario(Email)
WHERE Email IS NOT NULL AND IsDeleted = 0;

/* Un solo usuario del sistema. */
CREATE UNIQUE INDEX UX_Usuario_EsSistema
ON Usuario(EsSistema)
WHERE EsSistema = 1;

GO

/* ----------------------------------------------------------------------------
   SEEDS - el usuario 1 (SISTEMA), al que apuntan las semillas de todos los scripts.
   Es su propio autor: la FK de CreateUserId se valida con la fila ya insertada.
   El primer administrador real no va en un script (seria una clave en el repo):
   se crea con el comando de alta inicial de la API.
   ---------------------------------------------------------------------------- */
SET IDENTITY_INSERT Usuario ON;

INSERT INTO Usuario (Id, NombreUsuario, Nombre, Apellido, ClaveHash, DebeCambiarClave, EsSistema, CreateUserId)
SELECT 1, 'SISTEMA', 'Sistema', 'MIGASOFT', NULL, 0, 1, 1
WHERE NOT EXISTS (SELECT 1 FROM Usuario WHERE Id = 1);

SET IDENTITY_INSERT Usuario OFF;
