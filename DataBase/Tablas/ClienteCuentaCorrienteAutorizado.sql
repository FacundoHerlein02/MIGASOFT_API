USE MIGASOFT;
GO

CREATE TABLE ClienteCuentaCorrienteAutorizado
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteCuentaCorrienteId INT NOT NULL,
	/* El autorizado es un cliente ya registrado, no un dato suelto. */
	ClienteId INT NOT NULL,
	Observaciones VARCHAR(200) NULL,
	Activo BIT NOT NULL CONSTRAINT DF_ClienteCuentaCorrienteAutorizado_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteCuentaCorrienteAutorizado_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_ClienteCuentaCorrienteAutorizado_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,
	/* Concurrencia optimista: cada autorizado se edita de a uno desde su ABM. */
	RowVersion ROWVERSION NOT NULL,

	CONSTRAINT PK_ClienteCuentaCorrienteAutorizado PRIMARY KEY (Id),

	CONSTRAINT FK_ClienteCuentaCorrienteAutorizado_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorrienteAutorizado_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorrienteAutorizado_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorrienteAutorizado_Cuenta
	FOREIGN KEY (ClienteCuentaCorrienteId) REFERENCES ClienteCuentaCorriente(Id),

	CONSTRAINT FK_ClienteCuentaCorrienteAutorizado_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id)
)

/* Un cliente no queda autorizado dos veces en la misma cuenta. */
CREATE UNIQUE INDEX UX_ClienteCuentaCorrienteAutorizado_Cuenta_Cliente
ON ClienteCuentaCorrienteAutorizado(ClienteCuentaCorrienteId, ClienteId)
WHERE IsDeleted = 0;

CREATE INDEX IX_ClienteCuentaCorrienteAutorizado_ClienteId
ON ClienteCuentaCorrienteAutorizado(ClienteId);