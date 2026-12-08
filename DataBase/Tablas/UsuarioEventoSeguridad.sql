USE MIGASOFT;
GO

/* Bitacora de seguridad: ingresos, bloqueos y cambios de acceso. Solo insercion: nunca se modifica ni se borra. */
CREATE TABLE UsuarioEventoSeguridad
(
	Id BIGINT IDENTITY(1,1) NOT NULL,
	/* NULL = intento con un nombre de usuario que no existe. El nombre tipeado no se guarda:
	   muchas veces es una clave escrita en el campo equivocado. */
	UsuarioId INT NULL,
	Tipo VARCHAR(30) NOT NULL,
	EventoDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UsuarioEventoSeguridad_EventoDate DEFAULT SYSUTCDATETIME(),
	Ip VARCHAR(45) NULL,
	/* Quien lo hizo cuando no es el propio usuario (p. ej. un administrador que le resetea la clave). */
	ActorUserId INT NULL,
	/* Dato adicional sin secretos (p. ej. que permisos cambiaron). Nunca claves ni tokens. */
	Detalle VARCHAR(400) NULL,

	CONSTRAINT PK_UsuarioEventoSeguridad PRIMARY KEY (Id),

	CONSTRAINT FK_UsuarioEventoSeguridad_Usuario
	FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),

	CONSTRAINT FK_UsuarioEventoSeguridad_ActorUser
	FOREIGN KEY (ActorUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_UsuarioEventoSeguridad_Tipo
	CHECK (Tipo IN (
		'LOGIN_OK',             -- ingreso correcto
		'LOGIN_FALLIDO',        -- usuario o clave incorrectos
		'LOGIN_RECHAZADO',      -- usuario bloqueado (no se verifica la clave), o inactivo con la clave correcta
		'BLOQUEO',              -- se bloqueo por intentos fallidos
		'LOGOUT',
		'REUSO_TOKEN',          -- llego un refresh token ya usado: se revoco la familia
		'CAMBIO_CLAVE',         -- la cambio el propio usuario
		'RESETEO_CLAVE',        -- se la reseteo un administrador
		'CIERRE_SESIONES',      -- se cerraron todas sus sesiones
		'ACCESOS_MODIFICADOS',  -- cambiaron sus grupos o sus permisos individuales
		'ALTA',
		'BAJA',
		'ACTIVACION',
		'DESACTIVACION',
		'NOMBRE_USUARIO_MODIFICADO'  -- un administrador le cambio el login (Detalle: viejo -> nuevo)
	))
)

/* Historial de un usuario, del mas reciente al mas viejo. */
CREATE INDEX IX_UsuarioEventoSeguridad_UsuarioId
ON UsuarioEventoSeguridad(UsuarioId, EventoDateUtc DESC);

/* Revisar un periodo (p. ej. intentos fallidos de la ultima hora). */
CREATE INDEX IX_UsuarioEventoSeguridad_EventoDate
ON UsuarioEventoSeguridad(EventoDateUtc);
