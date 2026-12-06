USE MIGASOFT;
GO

CREATE TABLE ComprobanteCAE
(
	Id INT IDENTITY(1,1) NOT NULL,
	ComprobanteId INT NOT NULL,
	/* CAE = autorizacion en linea. CAEA = anticipado (contingencia). CAI = preimpreso historico. */
	TipoAutorizacion VARCHAR(4) NOT NULL,
	/* 0 = ARCA rechazo la solicitud: el comprobante no se emitio. */
	Aprobado BIT NOT NULL,
	/* Resultado de WSFE ('A', 'R', 'P') o codigo de error de la solicitud. */
	CodigoResultado VARCHAR(10) NULL,
	/* Con CAEA se guarda el numero de CAEA, no un CAE por comprobante. */
	CAE VARCHAR(14) NULL,
	CAEVencimiento DATE NULL,
	/* Errores y observaciones que devolvio ARCA, concatenados. */
	Observaciones VARCHAR(1000) NULL,
	/* Intercambio exacto con ARCA: prueba de lo declarado y de lo respondido.
	   NVARCHAR porque el XML no es ASCII garantizado. */
	SolicitudXml NVARCHAR(MAX) NULL,
	RespuestaXml NVARCHAR(MAX) NULL,
	/* Es un log: append-only, sin borrado ni edicion. */
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ComprobanteCAE_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_ComprobanteCAE PRIMARY KEY (Id),

	CONSTRAINT FK_ComprobanteCAE_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_ComprobanteCAE_Comprobante
	FOREIGN KEY (ComprobanteId) REFERENCES Comprobante(Id),

	CONSTRAINT CK_ComprobanteCAE_TipoAutorizacion
	CHECK (TipoAutorizacion IN ('CAE', 'CAEA', 'CAI')),

	/* Aprobado y rechazado son dos estados completos. No hay estado intermedio. */
	CONSTRAINT CK_ComprobanteCAE_Resultado
	CHECK (
		   (Aprobado = 0 AND CAE IS NULL AND CAEVencimiento IS NULL)
		OR (Aprobado = 1 AND CAE IS NOT NULL AND CAEVencimiento IS NOT NULL)
	)
)

/* Un comprobante no puede tener dos autorizaciones aprobadas.
   Un reintento que responde OK dos veces dejaria dos CAE validos. */
CREATE UNIQUE INDEX UX_ComprobanteCAE_Comprobante_Aprobado
ON ComprobanteCAE(ComprobanteId)
WHERE Aprobado = 1;

/* Los intentos rechazados no tienen tope y no entran en el indice filtrado. */
CREATE INDEX IX_ComprobanteCAE_ComprobanteId
ON ComprobanteCAE(ComprobanteId);

/* Busqueda por numero de CAE en un reprint. */
CREATE INDEX IX_ComprobanteCAE_CAE
ON ComprobanteCAE(CAE)
WHERE CAE IS NOT NULL;