USE MIGASOFT;
GO

CREATE TABLE MarcaTarjeta
(
	Id INT IDENTITY(1,1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_MarcaTarjeta_Activo DEFAULT 1,
	RowVersion ROWVERSION NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MarcaTarjeta_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_MarcaTarjeta_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_MarcaTarjeta PRIMARY KEY (Id),

	CONSTRAINT FK_MarcaTarjeta_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_MarcaTarjeta_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_MarcaTarjeta_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_MarcaTarjeta_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)

CREATE UNIQUE INDEX UX_MarcaTarjeta_Descripcion
ON MarcaTarjeta(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM MarcaTarjeta)
BEGIN
	INSERT INTO MarcaTarjeta (Descripcion, Activo, CreateUserId)
	VALUES
		('Visa',             1, @AuditUserId),
		('Mastercard',       1, @AuditUserId),
		('American Express', 1, @AuditUserId),
		('Cabal',            1, @AuditUserId),
		('Naranja',          1, @AuditUserId);
END