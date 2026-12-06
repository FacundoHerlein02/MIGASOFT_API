USE MIGASOFT;
GO

CREATE TABLE Cheque
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* 'P' propio (lo emitimos nosotros), 'T' de terceros (lo recibimos de un cliente). */
	Tipo CHAR(1) NOT NULL,
	BancoId INT NOT NULL,
	SucursalBanco VARCHAR(10) NULL,
	Numero VARCHAR(20) NOT NULL,
	/* Emisor del cheque. NULL en los propios. */
	CUITEmisor VARCHAR(11) NULL,
	EmisorNombre VARCHAR(100) NULL,
	FechaEmision DATE NOT NULL,
	/* Fecha del cheque: la que manda para depositarlo. */
	FechaPago DATE NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	MonedaId INT NOT NULL,
	/* Cheque de pago diferido / e-cheq. */
	EsDiferido BIT NOT NULL CONSTRAINT DF_Cheque_EsDiferido DEFAULT 0,
	Observaciones VARCHAR(200) NULL,
	/* Se carga a mano y se tipea mal: se corrige. Una vez con movimientos, la FK lo protege. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Cheque_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,	

	CONSTRAINT PK_Cheque PRIMARY KEY (Id),

	CONSTRAINT FK_Cheque_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Cheque_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Cheque_Banco
	FOREIGN KEY (BancoId) REFERENCES Banco(Id),
	CONSTRAINT FK_Cheque_Moneda
	FOREIGN KEY (MonedaId) REFERENCES Moneda(Id),

	CONSTRAINT CK_Cheque_Tipo
	CHECK (Tipo IN ('P', 'T')),

	CONSTRAINT CK_Cheque_Numero
	CHECK (LEN(LTRIM(RTRIM(Numero))) > 0),

	CONSTRAINT CK_Cheque_Importe
	CHECK (Importe > 0),

	/* El cheque no se puede pagar antes de existir. */
	CONSTRAINT CK_Cheque_Fechas
	CHECK (FechaPago >= FechaEmision),

	/* El CUIT existe con 11 digitos o no existe. */
	CONSTRAINT CK_Cheque_CUITEmisor
	CHECK (CUITEmisor IS NULL OR LEN(CUITEmisor) = 11)
)

/* El mismo cheque fisico no se carga dos veces: mismo banco, numero y emisor.
Los NULL de CUITEmisor cuentan como valor, asi que dos propios con el mismo
numero tampoco se pueden duplicar. */
CREATE UNIQUE INDEX UX_Cheque_Banco_Numero_Emisor
ON Cheque(BancoId, Numero, CUITEmisor);

/* Agenda de vencimientos de cartera. */
CREATE INDEX IX_Cheque_FechaPago
ON Cheque(FechaPago)
INCLUDE (BancoId, Numero, Importe);