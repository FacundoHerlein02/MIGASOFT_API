USE MIGASOFT;
GO

CREATE TABLE Provincia
(
	Id INT IDENTITY(1,1) NOT NULL,
	Codigo VARCHAR(2) NOT NULL,
	/* CI_AI: la comparacion ignora las tildes, asi el indice unico atrapa
	   el mismo nombre tipeado con y sin acento. */
	Nombre VARCHAR(50) COLLATE Modern_Spanish_CI_AI NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Provincia_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Provincia_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Provincia_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_Provincia PRIMARY KEY (Id),

	CONSTRAINT FK_Provincia_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Provincia_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Provincia_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Provincia_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_Provincia_Nombre
	CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0)
)

CREATE UNIQUE INDEX UX_Provincia_Codigo
ON Provincia(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_Provincia_Nombre
ON Provincia(Nombre)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - 24 jurisdicciones de primer nivel
   Codigo = codigo de provincia de ARCA/AFIP (00 = CABA).
   Verificar contra el padron oficial antes de integrar WSFE.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM Provincia)
BEGIN
	INSERT INTO Provincia (Codigo, Nombre, Activo, CreateUserId)
	VALUES
		('00', 'Ciudad Autonoma de Buenos Aires', 1, @AuditUserId),
		('01', 'Buenos Aires',                   1, @AuditUserId),
		('02', 'Catamarca',                      1, @AuditUserId),
		('03', 'Cordoba',                        1, @AuditUserId),
		('04', 'Corrientes',                     1, @AuditUserId),
		('05', 'Chaco',                          1, @AuditUserId),
		('06', 'Chubut',                         1, @AuditUserId),
		('07', 'Entre Rios',                     1, @AuditUserId),
		('08', 'Formosa',                        1, @AuditUserId),
		('09', 'Jujuy',                          1, @AuditUserId),
		('10', 'La Pampa',                       1, @AuditUserId),
		('11', 'La Rioja',                       1, @AuditUserId),
		('12', 'Mendoza',                        1, @AuditUserId),
		('13', 'Misiones',                       1, @AuditUserId),
		('14', 'Neuquen',                        1, @AuditUserId),
		('15', 'Rio Negro',                      1, @AuditUserId),
		('16', 'Salta',                          1, @AuditUserId),
		('17', 'San Juan',                       1, @AuditUserId),
		('18', 'San Luis',                       1, @AuditUserId),
		('19', 'Santa Cruz',                     1, @AuditUserId),
		('20', 'Santa Fe',                       1, @AuditUserId),
		('21', 'Santiago del Estero',            1, @AuditUserId),
		('22', 'Tierra del Fuego',               1, @AuditUserId),
		('23', 'Tucuman',                        1, @AuditUserId);
END