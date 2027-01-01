USE MIGASOFT;
GO

/* Cada cambio del limite de credito de una cuenta. Solo se agregan filas: no se editan ni se borran.
   Alcanza para saber que limite habia en una fecha: el LimiteNuevo del ultimo cambio anterior a ella; si no hay, el
   LimiteAnterior del primero que le sigue; y si nunca cambio, el de la cuenta. Por eso el alta no agrega fila. */
CREATE TABLE ClienteCuentaCorrienteLimiteCambio
(
	Id INT IDENTITY(1,1) NOT NULL,
	ClienteCuentaCorrienteId INT NOT NULL,
	/* NULL = sin limite, en los dos. */
	LimiteAnterior DECIMAL(18,2) NULL,
	LimiteNuevo DECIMAL(18,2) NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ClienteCuentaCorrienteLimiteCambio_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ClienteCuentaCorrienteLimiteCambio PRIMARY KEY (Id),

	CONSTRAINT FK_ClienteCuentaCorrienteLimiteCambio_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ClienteCuentaCorrienteLimiteCambio_Cuenta
	FOREIGN KEY (ClienteCuentaCorrienteId) REFERENCES ClienteCuentaCorriente(Id),

	CONSTRAINT CK_ClienteCuentaCorrienteLimiteCambio_Limites
	CHECK ((LimiteAnterior IS NULL OR LimiteAnterior >= 0) AND (LimiteNuevo IS NULL OR LimiteNuevo >= 0)),

	/* Guardar la cuenta sin tocar el limite no es un cambio. */
	CONSTRAINT CK_ClienteCuentaCorrienteLimiteCambio_Distinto
	CHECK (
		   (LimiteAnterior IS NULL AND LimiteNuevo IS NOT NULL)
		OR (LimiteAnterior IS NOT NULL AND LimiteNuevo IS NULL)
		OR (LimiteAnterior IS NOT NULL AND LimiteNuevo IS NOT NULL AND LimiteAnterior <> LimiteNuevo)
	)
)

/* Los cambios de una cuenta, en orden. */
CREATE INDEX IX_ClienteCuentaCorrienteLimiteCambio_Cuenta
ON ClienteCuentaCorrienteLimiteCambio(ClienteCuentaCorrienteId, CreatedDateUtc)
INCLUDE (LimiteAnterior, LimiteNuevo);
