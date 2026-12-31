USE MIGASOFT;
GO

/* Los tributos de un documento, sin el IVA: una fila por tipo y jurisdiccion. Una venta con percepcion de
   IIBB de dos provincias lleva dos filas. Cuelga de Documento para que ventas y, a futuro, compras usen la
   misma tabla: el tipo de documento dice si la percepcion se cobro o la cobraron.
   Todo queda congelado al emitir: el padron cambia y el documento no. No se edita ni se borra. */
CREATE TABLE DocumentoTributo
(
	Id INT IDENTITY(1,1) NOT NULL,
	DocumentoId INT NOT NULL,
	TipoTributoId INT NOT NULL,
	/* Jurisdiccion. NULL = tributo nacional. */
	ProvinciaId INT NULL,
	/* Lo que se imprime. En un tributo municipal dice de que municipio es. */
	Descripcion VARCHAR(100) NOT NULL,
	BaseImponible DECIMAL(18,2) NOT NULL,
	/* Porcentaje. 0 = importe fijo, sin alicuota. */
	Alicuota DECIMAL(7,4) NOT NULL,
	Importe DECIMAL(18,2) NOT NULL,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_DocumentoTributo_CreatedDate DEFAULT SYSUTCDATETIME(),

	CONSTRAINT PK_DocumentoTributo PRIMARY KEY (Id),

	CONSTRAINT FK_DocumentoTributo_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_DocumentoTributo_Documento
	FOREIGN KEY (DocumentoId) REFERENCES Documento(Id),
	CONSTRAINT FK_DocumentoTributo_TipoTributo
	FOREIGN KEY (TipoTributoId) REFERENCES TipoTributo(Id),
	CONSTRAINT FK_DocumentoTributo_Provincia
	FOREIGN KEY (ProvinciaId) REFERENCES Provincia(Id),

	CONSTRAINT CK_DocumentoTributo_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_DocumentoTributo_BaseImponible
	CHECK (BaseImponible >= 0),

	CONSTRAINT CK_DocumentoTributo_Alicuota
	CHECK (Alicuota >= 0 AND Alicuota <= 100),

	/* Un tributo en cero no se cobro: no lleva fila. */
	CONSTRAINT CK_DocumentoTributo_Importe
	CHECK (Importe > 0)
)

/* El mismo tributo de la misma jurisdiccion no se cobra dos veces en un documento. Dos municipios de una
   provincia se distinguen por la descripcion. Los NULL de ProvinciaId cuentan como valor. */
CREATE UNIQUE INDEX UX_DocumentoTributo_Documento_Tipo_Provincia
ON DocumentoTributo(DocumentoId, TipoTributoId, ProvinciaId, Descripcion);

/* Total de un tributo por jurisdiccion en un periodo. */
CREATE INDEX IX_DocumentoTributo_TipoTributo_Provincia
ON DocumentoTributo(TipoTributoId, ProvinciaId)
INCLUDE (DocumentoId, BaseImponible, Importe);
