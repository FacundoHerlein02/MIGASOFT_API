USE MIGASOFT;
GO

CREATE TABLE ClienteCuentaCorriente
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteId INT NOT NULL,
	MonedaId INT NOT NULL,
	/* NULL = sin limite. */
	LimiteCredito DECIMAL(18,2) NULL,
	Observaciones VARCHAR(200) NULL,
	Activo BIT NOT NULL CONSTRAINT DF_ClienteCuentaCorriente_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteCuentaCorriente_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_ClienteCuentaCorriente_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,
	/* Concurrencia optimista: la cuenta se edita desde su ABM y desde la modificacion del cliente. */
	RowVersion ROWVERSION NOT NULL,

	CONSTRAINT PK_ClienteCuentaCorriente PRIMARY KEY (Id),

	CONSTRAINT FK_ClienteCuentaCorriente_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorriente_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorriente_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorriente_Cliente
	FOREIGN KEY (ClienteId) REFERENCES Cliente(Id),

	CONSTRAINT FK_ClienteCuentaCorriente_Moneda
	FOREIGN KEY (MonedaId) REFERENCES Moneda(Id),

	CONSTRAINT CK_ClienteCuentaCorriente_LimiteCredito
	CHECK (LimiteCredito IS NULL OR LimiteCredito >= 0)
)

/* Una cuenta corriente por cliente y moneda. Nunca se suman monedas distintas. */
CREATE UNIQUE INDEX UX_ClienteCuentaCorriente_Cliente_Moneda
ON ClienteCuentaCorriente(ClienteId, MonedaId)
WHERE IsDeleted = 0;

CREATE INDEX IX_ClienteCuentaCorriente_MonedaId
ON ClienteCuentaCorriente(MonedaId);