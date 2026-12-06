USE MIGASOFT;
GO

CREATE TABLE ChequeKardexTipoMov
(
	Id CHAR(1) NOT NULL,
	Descripcion VARCHAR(50) NOT NULL,
	/* 'S' suma custodia (el cheque entra a cartera), 'R' la resta (sale). */
	Impacto CHAR(1) NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ChequeKardexTipoMov_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_ChequeKardexTipoMov_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_ChequeKardexTipoMov PRIMARY KEY (Id),

	CONSTRAINT FK_ChequeKardexTipoMov_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ChequeKardexTipoMov_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ChequeKardexTipoMov_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_ChequeKardexTipoMov_Impacto
	CHECK (Impacto IN ('S', 'R'))	
)

CREATE UNIQUE INDEX UX_ChequeKardexTipoMov_Descripcion
ON ChequeKardexTipoMov(Descripcion)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS
   El rechazo SUMA custodia: el cheque vuelve a estar en nuestro poder.
   Deposito y descuento en banco NO son lo mismo: el descuento genera deuda.
   La baja de cartera es el unico movimiento que no deja rastro en ningun otro lado.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM ChequeKardexTipoMov)
BEGIN
	INSERT INTO ChequeKardexTipoMov
		(Id, Descripcion, Impacto, CreateUserId)
	VALUES
		('I', 'Ingreso a cartera',        'S', @AuditUserId),
		('D', 'Deposito en banco',        'R', @AuditUserId),
		('B', 'Descuento en banco',       'R', @AuditUserId),
		('P', 'Endoso a proveedor',       'R', @AuditUserId),
		('C', 'Endoso a cliente',         'R', @AuditUserId),
		('R', 'Rechazo',                  'S', @AuditUserId),
		('V', 'Devolucion al cliente',    'R', @AuditUserId),
		('X', 'Baja de cartera',          'R', @AuditUserId);
END