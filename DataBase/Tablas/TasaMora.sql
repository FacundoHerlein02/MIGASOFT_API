USE MIGASOFT;
GO

CREATE TABLE TasaMora
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Historia de vigencias: la tasa aplicable es la ultima con fecha <= hoy. */
	FechaVigenciaDesde DATE NOT NULL,
	/* Porcentaje mensual. 3.500000 = 3,5% mensual. */
	TasaMensual DECIMAL(9,6) NOT NULL,
	DiasGracia SMALLINT NOT NULL CONSTRAINT DF_TasaMora_DiasGracia DEFAULT 0,
	/* Divisor para el calculo diario. 30 = mes comercial. */
	DiasBase SMALLINT NOT NULL CONSTRAINT DF_TasaMora_DiasBase DEFAULT 30,
	Activo BIT NOT NULL CONSTRAINT DF_TasaMora_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TasaMora_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TasaMora_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TasaMora PRIMARY KEY (Id),

	CONSTRAINT FK_TasaMora_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TasaMora_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TasaMora_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_TasaMora_TasaMensual
	CHECK (TasaMensual >= 0),

	CONSTRAINT CK_TasaMora_DiasGracia
	CHECK (DiasGracia >= 0),

	CONSTRAINT CK_TasaMora_DiasBase
	CHECK (DiasBase > 0)
)

CREATE UNIQUE INDEX UX_TasaMora_FechaVigenciaDesde
ON TasaMora(FechaVigenciaDesde)
WHERE IsDeleted = 0;