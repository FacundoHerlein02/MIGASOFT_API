USE MIGASOFT;
GO

/* El menu del sistema, en arbol. Solo se carga por script: una opcion nueva siempre viene con una pantalla nueva.
   Ocultar una opcion es UX, no seguridad: la opcion pide un permiso y la API controla ese mismo permiso. */
CREATE TABLE Opcion
(
	Id INT IDENTITY(1,1) NOT NULL,
	PadreId INT NULL,
	/* Clave estable que la UI traduce a una pantalla registrada en su codigo.
	   Nunca un path de DLL ni un nombre de clase: la base no decide que codigo se ejecuta. */
	Codigo VARCHAR(60) NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	Tooltip VARCHAR(200) NULL,
	/* Clave del icono, que resuelve la UI. */
	Icono VARCHAR(40) NULL,
	/* Posicion entre las opciones del mismo padre. */
	Orden INT NOT NULL CONSTRAINT DF_Opcion_Orden DEFAULT 0,
	/* Permiso para verla. NULL = carpeta: se ve si tiene alguna opcion hija visible. */
	PermisoId INT NULL,
	/* 0 = apagada para todos, tenga el permiso que tenga. */
	Activo BIT NOT NULL CONSTRAINT DF_Opcion_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Opcion_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Opcion_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_Opcion PRIMARY KEY (Id),

	CONSTRAINT FK_Opcion_Padre
	FOREIGN KEY (PadreId) REFERENCES Opcion(Id),

	CONSTRAINT FK_Opcion_Permiso
	FOREIGN KEY (PermisoId) REFERENCES Permiso(Id),

	CONSTRAINT FK_Opcion_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Opcion_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Opcion_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Opcion_Codigo
	CHECK (LEN(Codigo) > 0 AND Codigo NOT LIKE '% %'),

	CONSTRAINT CK_Opcion_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_Opcion_PadreDistinto
	CHECK (PadreId IS NULL OR PadreId <> Id)
)

CREATE UNIQUE INDEX UX_Opcion_Codigo
ON Opcion(Codigo)
WHERE IsDeleted = 0;

/* Soporte de la FK y de armar el arbol. */
CREATE INDEX IX_Opcion_PadreId
ON Opcion(PadreId);

CREATE INDEX IX_Opcion_PermisoId
ON Opcion(PermisoId);

GO

/* ----------------------------------------------------------------------------
   SEEDS - el menu de las pantallas que ya existen en la UI y tienen API.
   Primero las carpetas y despues sus hijas, enlazadas por Codigo. Fila por fila: se puede volver a correr.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO Opcion (PadreId, Codigo, Descripcion, Orden, PermisoId, CreateUserId)
SELECT NULL, v.Codigo, v.Descripcion, v.Orden, NULL, @AuditUserId
FROM (VALUES
	('CLIENTES',           'Clientes',           10),
	('CUENTAS_CORRIENTES', 'Cuentas corrientes', 20),
	('ENVASES',            'Envases',            30),
	('ARTICULOS',          N'Art' + NCHAR(237) + N'culos',     40),
	('CONFIGURACION',      N'Configuraci' + NCHAR(243) + N'n', 90)
) AS v (Codigo, Descripcion, Orden)
WHERE NOT EXISTS (SELECT 1 FROM Opcion o WHERE o.Codigo = v.Codigo AND o.IsDeleted = 0);

INSERT INTO Opcion (PadreId, Codigo, Descripcion, Orden, PermisoId, CreateUserId)
SELECT padre.Id, v.Codigo, v.Descripcion, v.Orden, p.Id, @AuditUserId
FROM (VALUES
	('CLIENTES',           'CLIENTES.ADMINISTRAR',           'Administrar clientes',               10, 'CLIENTES_VER'),
	('CUENTAS_CORRIENTES', 'CUENTAS_CORRIENTES.ADMINISTRAR', 'Administrar cuentas',                10, 'CUENTAS_CORRIENTES_VER'),
	('ENVASES',            'ENVASES.ADMINISTRAR',            'Administrar envases',                10, 'ENVASES_VER'),
	('ENVASES',            'ENVASES.MOVIMIENTOS',            'Movimientos de envases',             20, 'ENVASES_MOVIMIENTOS'),
	('ENVASES',            'ENVASES.STOCK',                  'Consultar stock de envases',         30, 'ENVASES_VER'),
	('ENVASES',            'ENVASES.CONSULTA_MOVIMIENTOS',   'Consultar movimientos de envases',   40, 'ENVASES_VER'),
	('ARTICULOS',          'ARTICULOS.ADMINISTRAR',          N'Administrar art' + NCHAR(237) + N'culos', 10, 'ARTICULOS_VER'),
	('CONFIGURACION',      'CONFIGURACION.USUARIOS',         'Usuarios',                           10, 'USUARIOS_ADMINISTRAR')
) AS v (Padre, Codigo, Descripcion, Orden, Permiso)
JOIN Opcion padre ON padre.Codigo = v.Padre AND padre.IsDeleted = 0
JOIN Permiso p ON p.Codigo = v.Permiso AND p.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM Opcion o WHERE o.Codigo = v.Codigo AND o.IsDeleted = 0);

/* Las descripciones con tilde (el script queda en ASCII: NCHAR(237) = i con tilde, NCHAR(243) = o con tilde).
   Corrige las bases que se sembraron sin tildes; en una base nueva no cambia nada. */
UPDATE o
SET Descripcion = v.Descripcion, UpdatedUserId = @AuditUserId, UpdatedDateUtc = SYSUTCDATETIME()
FROM Opcion o
JOIN (VALUES
	('ARTICULOS',             N'Art' + NCHAR(237) + N'culos'),
	('ARTICULOS.ADMINISTRAR', N'Administrar art' + NCHAR(237) + N'culos'),
	('CONFIGURACION',         N'Configuraci' + NCHAR(243) + N'n')
) AS v (Codigo, Descripcion) ON v.Codigo = o.Codigo
WHERE o.IsDeleted = 0 AND o.Descripcion <> v.Descripcion;
