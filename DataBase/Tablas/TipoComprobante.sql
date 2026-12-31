USE MIGASOFT;
GO

CREATE TABLE TipoComprobante
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Familia del comprobante, para los filtros del ABM. Un tipo pertenece a una sola. */
	TipoComprobanteGrupoId INT NOT NULL,
	Codigo VARCHAR(6) NOT NULL,
	Descripcion VARCHAR(80) NOT NULL,
	Abreviatura VARCHAR(10) NULL,
	/* Codigo de comprobante de ARCA (WSFE). NULL = documento interno que no se declara. */
	CodigoARCA INT NULL,
	Letra CHAR(1) NULL,
	/* 'D' suma deuda del cliente, 'C' la baja. NULL = documento no financiero.
	   Este es el unico indicador de "documento que afecta saldos".
	   Si la venta puntual va a cuenta corriente lo dice el Comprobante, no el tipo. */
	Signo CHAR(1) NULL,
	/* Direccion del movimiento de stock: 'S' suma, 'R' resta. NULL = no mueve stock.
	   Si el documento puntual mueve stock lo dice Comprobante.AfectaStock,
	   y si la linea mueve stock lo dice Articulo.ControlaStock. */
	ImpactoStock CHAR(1) NULL,
	Activo BIT NOT NULL CONSTRAINT DF_TipoComprobante_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_TipoComprobante_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_TipoComprobante_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_TipoComprobante PRIMARY KEY (Id),

	CONSTRAINT FK_TipoComprobante_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoComprobante_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoComprobante_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_TipoComprobante_Grupo
	FOREIGN KEY (TipoComprobanteGrupoId) REFERENCES TipoComprobanteGrupo(Id),

	CONSTRAINT CK_TipoComprobante_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_TipoComprobante_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_TipoComprobante_Letra
	CHECK (Letra IS NULL OR Letra IN ('A', 'B', 'C', 'M', 'E')),

	CONSTRAINT CK_TipoComprobante_Signo
	CHECK (Signo IS NULL OR Signo IN ('D', 'C')),

	CONSTRAINT CK_TipoComprobante_ImpactoStock
	CHECK (ImpactoStock IS NULL OR ImpactoStock IN ('S', 'R'))
)

CREATE UNIQUE INDEX UX_TipoComprobante_Codigo
ON TipoComprobante(Codigo)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_TipoComprobante_Descripcion
ON TipoComprobante(Descripcion)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_TipoComprobante_CodigoARCA
ON TipoComprobante(CodigoARCA)
WHERE CodigoARCA IS NOT NULL AND IsDeleted = 0;

/* Soporte de la FK y de la busqueda tipo -> grupo. */
CREATE INDEX IX_TipoComprobante_GrupoId
ON TipoComprobante(TipoComprobanteGrupoId);

GO

--/* ----------------------------------------------------------------------------
--   SEEDS PENDIENTES - recibos (cobranza) y remitos: activarlos con su etapa, por Codigo.
--   Sin "Presupuesto": un presupuesto no es un comprobante inmutable.
--   ---------------------------------------------------------------------------- */
--DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

--IF NOT EXISTS (SELECT 1 FROM TipoComprobante)
--BEGIN
--	INSERT INTO TipoComprobante
--		(TipoComprobanteGrupoId, Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Activo, CreateUserId)
--	SELECT g.Id, v.Codigo, v.Descripcion, v.Abreviatura, v.CodigoARCA, v.Letra, v.Signo, v.ImpactoStock, 1, @AuditUserId
--	FROM (VALUES
--		('RECA',   'Recibo A',           'RA',  4,    'A', 'C', NULL,   'RECIBOS_CLIENTES'),
--		('RECB',   'Recibo B',           'RB',  9,    'B', 'C', NULL,   'RECIBOS_CLIENTES'),
--		('RECC',   'Recibo C',           'RC',  15,   'C', 'C', NULL,   'RECIBOS_CLIENTES'),
--		('REMITO', 'Remito',             'REM', NULL, NULL, NULL, 'R', 'REMITOS_CLIENTES')
--	) AS v (Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Grupo)
--	JOIN TipoComprobanteGrupo g ON g.Codigo = v.Grupo;
--END

GO

/* ----------------------------------------------------------------------------
   SEEDS - documentos internos de stock. No se declaran a ARCA ni afectan saldos.
   Se insertan fila por fila (por Codigo) y no con "si la tabla esta vacia": asi se
   pueden sumar tipos y volver a correr la semilla.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO TipoComprobante
	(TipoComprobanteGrupoId, Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Activo, CreateUserId)
SELECT g.Id, v.Codigo, v.Descripcion, v.Abreviatura, NULL, NULL, NULL, v.ImpactoStock, 1, @AuditUserId
FROM (VALUES
	('AJI', 'Ajuste de ingreso',     'AJI', 'S', 'AJUSTES_STOCK'),
	('AJE', 'Ajuste de egreso',      'AJE', 'R', 'AJUSTES_STOCK'),
	('MER', 'Merma',                 'MER', 'R', 'AJUSTES_STOCK'),
	('TRS', 'Transferencia salida',  'TRS', 'R', 'TRANSFERENCIAS_STOCK'),
	('TRE', 'Transferencia entrada', 'TRE', 'S', 'TRANSFERENCIAS_STOCK')
) AS v (Codigo, Descripcion, Abreviatura, ImpactoStock, Grupo)
JOIN TipoComprobanteGrupo g ON g.Codigo = v.Grupo
WHERE NOT EXISTS (SELECT 1 FROM TipoComprobante t WHERE t.Codigo = v.Codigo AND t.IsDeleted = 0);

GO

/* ----------------------------------------------------------------------------
   SEEDS - comprobantes fiscales de clientes, con su codigo de ARCA.
   Una nota de credito por devolucion y una por importe son el mismo tipo: comparten
   codigo y numeracion. Si devuelve stock lo dice Comprobante.AfectaStock.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO TipoComprobante
	(TipoComprobanteGrupoId, Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Activo, CreateUserId)
SELECT g.Id, v.Codigo, v.Descripcion, v.Abreviatura, v.CodigoARCA, v.Letra, v.Signo, v.ImpactoStock, 1, @AuditUserId
FROM (VALUES
	('FACTA', 'Factura A',         'FA',  1,  'A', 'D', 'R',  'FACTURAS_CLIENTES'),
	('FACTB', 'Factura B',         'FB',  6,  'B', 'D', 'R',  'FACTURAS_CLIENTES'),
	('FACTC', 'Factura C',         'FC',  11, 'C', 'D', 'R',  'FACTURAS_CLIENTES'),
	('NCA',   'Nota de Credito A', 'NCA', 3,  'A', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NCB',   'Nota de Credito B', 'NCB', 8,  'B', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NCC',   'Nota de Credito C', 'NCC', 13, 'C', 'C', 'S',  'NOTAS_CREDITO_CLIENTES'),
	('NDA',   'Nota de Debito A',  'NDA', 2,  'A', 'D', NULL, 'NOTAS_DEBITO_CLIENTES'),
	('NDB',   'Nota de Debito B',  'NDB', 7,  'B', 'D', NULL, 'NOTAS_DEBITO_CLIENTES'),
	('NDC',   'Nota de Debito C',  'NDC', 12, 'C', 'D', NULL, 'NOTAS_DEBITO_CLIENTES')
) AS v (Codigo, Descripcion, Abreviatura, CodigoARCA, Letra, Signo, ImpactoStock, Grupo)
JOIN TipoComprobanteGrupo g ON g.Codigo = v.Grupo AND g.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM TipoComprobante t WHERE t.Codigo = v.Codigo AND t.IsDeleted = 0);
