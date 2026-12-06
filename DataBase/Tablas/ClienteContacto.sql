USE MIGASOFT;
GO

CREATE TABLE ClienteContacto
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteId INT NOT NULL,
	TipoContactoId INT NOT NULL,
	Valor VARCHAR(200) NOT NULL,
	ValorNormalizado VARCHAR(200) NOT NULL,
	EsPrincipal BIT NOT NULL CONSTRAINT DF_ClienteContacto_EsPrincipal DEFAULT 0,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteContacto_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_ClienteContacto_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_ClienteContacto PRIMARY KEY (Id),

	CONSTRAINT FK_ClienteContacto_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteContacto_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteContacto_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteContacto_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),
	CONSTRAINT FK_ClienteContacto_TipoContacto
	FOREIGN KEY (TipoContactoId) REFERENCES TipoContacto(Id),

	/* Valor guarda lo que escribio el operador; ValorNormalizado lo calcula el caso de uso
	   (email en minusculas, telefono solo digitos) para buscar y deduplicar. */
	CONSTRAINT CK_ClienteContacto_Valor
	CHECK (LEN(LTRIM(RTRIM(Valor))) > 0),
	CONSTRAINT CK_ClienteContacto_ValorNormalizado
	CHECK (LEN(LTRIM(RTRIM(ValorNormalizado))) > 0)
)

/* Como maximo un contacto principal por tipo y cliente:
   un email principal Y un celular principal al mismo tiempo. */
CREATE UNIQUE INDEX UX_ClienteContacto_Principal
ON ClienteContacto(ClienteId, TipoContactoId)
WHERE EsPrincipal = 1 AND IsDeleted = 0;

CREATE INDEX IX_ClienteContacto_ClienteId
ON ClienteContacto(ClienteId)
INCLUDE (TipoContactoId, Valor, EsPrincipal)
WHERE IsDeleted = 0;

/* Buscar un cliente por telefono o email. */
CREATE INDEX IX_ClienteContacto_ValorNormalizado
ON ClienteContacto(ValorNormalizado)
WHERE IsDeleted = 0;

CREATE INDEX IX_ClienteContacto_TipoContactoId
ON ClienteContacto(TipoContactoId);