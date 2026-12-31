/* ============================================================================
   Etapa 2, paso 3b (categorias de IVA de ARCA y consumidor final por sucursal): lleva una base existente
   al esquema de DataBase/Tablas. Va despues de 2026-12-31_Etapa2_FacturaContado.sql.
   No borra datos. Las categorias que ya estaban conservan su Id: los clientes no cambian.
   Es todo o nada: si algo falla, no queda ningun cambio aplicado.
   Se corre una sola vez; una base creada desde cero con DataBase/Tablas no lo necesita.
   Despues: scaffold (Documentacion/DbFirst_Scaffold.txt).
   ============================================================================ */
USE MIGASOFT;
GO

/* Los indices filtrados lo exigen, y sqlcmd arranca con esto apagado. */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

SET XACT_ABORT ON;
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

BEGIN TRANSACTION;

/* ---------------------------------------------------------------- CategoriaIVA */
/* Las once condiciones de ARCA (ultima tabla del manual WSFEv1), las mismas de DataBase/Tablas. */
CREATE TABLE #Categorias
(
	Codigo VARCHAR(2) COLLATE DATABASE_DEFAULT NOT NULL,
	Descripcion VARCHAR(50) COLLATE DATABASE_DEFAULT NOT NULL,
	CodigoArca SMALLINT NOT NULL,
	LetraFactura CHAR(1) COLLATE DATABASE_DEFAULT NOT NULL
);
INSERT INTO #Categorias (Codigo, Descripcion, CodigoArca, LetraFactura) VALUES
	('RI', 'Responsable Inscripto',                         1,  'A'),
	('MO', 'Monotributo',                                   6,  'A'),
	('EX', 'Exento',                                        4,  'B'),
	('CF', 'Consumidor Final',                              5,  'B'),
	('NC', 'No Categorizado',                               7,  'B'),
	('PE', 'Proveedor del Exterior',                        8,  'B'),
	('CE', 'Cliente del Exterior',                          9,  'B'),
	('IL', 'IVA Liberado Ley 19.640',                       10, 'B'),
	('MS', 'Monotributista Social',                         13, 'A'),
	('NA', 'IVA No Alcanzado',                              15, 'B'),
	('MP', 'Monotributo Trabajador Independiente Promovido', 16, 'A');

/* Una categoria propia no tiene codigo de ARCA conocido: hay que decidir a cual equivale. */
IF EXISTS (SELECT 1 FROM CategoriaIVA c WHERE NOT EXISTS (SELECT 1 FROM #Categorias v WHERE v.Codigo = c.Codigo))
	THROW 50000, 'Hay una categoria de IVA que no es RI, MO, EX ni CF: hay que asignarle su codigo de ARCA antes de seguir. No se aplico ningun cambio.', 1;

/* El valor inicial es solo para poder agregar las columnas: se completa abajo y no queda como DEFAULT. */
ALTER TABLE CategoriaIVA ADD
	CodigoArca SMALLINT NOT NULL CONSTRAINT DF_CategoriaIVA_Provisorio1 DEFAULT 0,
	LetraFactura CHAR(1) NOT NULL CONSTRAINT DF_CategoriaIVA_Provisorio2 DEFAULT '';

/* Lo que usa una columna recien agregada va en EXEC: en el mismo lote todavia no existe. */
EXEC sp_executesql N'
UPDATE c
SET CodigoArca = v.CodigoArca, LetraFactura = v.LetraFactura
FROM CategoriaIVA c
JOIN #Categorias v ON v.Codigo = c.Codigo;

INSERT INTO CategoriaIVA (Codigo, Descripcion, CodigoArca, LetraFactura, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.CodigoArca, v.LetraFactura, @AuditUserId
FROM #Categorias v
WHERE NOT EXISTS (SELECT 1 FROM CategoriaIVA c WHERE c.Codigo = v.Codigo AND c.IsDeleted = 0);

ALTER TABLE CategoriaIVA ADD
	CONSTRAINT CK_CategoriaIVA_CodigoArca
	CHECK (CodigoArca > 0),
	CONSTRAINT CK_CategoriaIVA_LetraFactura
	CHECK (LetraFactura IN (''A'', ''B''));

CREATE UNIQUE INDEX UX_CategoriaIVA_CodigoArca
ON CategoriaIVA(CodigoArca)
WHERE IsDeleted = 0;', N'@AuditUserId INT', @AuditUserId;

ALTER TABLE CategoriaIVA DROP CONSTRAINT DF_CategoriaIVA_Provisorio1, CONSTRAINT DF_CategoriaIVA_Provisorio2;
DROP TABLE #Categorias;

/* ---------------------------------------------------------------- Comprobante */
ALTER TABLE Comprobante ADD
	ReceptorCategoriaIVAId INT NULL,
	CONSTRAINT FK_Comprobante_ReceptorCategoriaIVA
	FOREIGN KEY (ReceptorCategoriaIVAId) REFERENCES CategoriaIVA(Id);

/* Lo ya emitido no guardo la categoria: se completa con la que el cliente tiene hoy, la unica que se conoce. */
EXEC(N'
UPDATE co
SET ReceptorCategoriaIVAId = cl.CategoriaIVAId
FROM Comprobante co
JOIN Cliente cl ON cl.Id = co.ClienteId
WHERE co.ReceptorDocTipo IS NOT NULL;');

/* ---------------------------------------------------------------- Cliente */
/* Puede haber varios consumidores finales, y repiten entre ellos el CUIT de la empresa. */
DROP INDEX UX_Cliente_EsConsumidorFinal ON Cliente;
DROP INDEX UX_Cliente_CUIT ON Cliente;

CREATE UNIQUE INDEX UX_Cliente_CUIT
ON Cliente(CUIT)
WHERE IsDeleted = 0 AND EsConsumidorFinal = 0;

/* ---------------------------------------------------------------- Sucursal */
ALTER TABLE Sucursal ADD
	ClienteConsumidorFinalId INT NULL,
	CONSTRAINT FK_Sucursal_ClienteConsumidorFinal
	FOREIGN KEY (ClienteConsumidorFinalId) REFERENCES Cliente(Id);

/* Hasta ahora habia uno solo y servia para todas: si ya esta cargado y activo, queda asignado a cada sucursal. */
EXEC(N'
UPDATE Sucursal
SET ClienteConsumidorFinalId = (SELECT Id FROM Cliente WHERE EsConsumidorFinal = 1 AND Activo = 1 AND IsDeleted = 0)
WHERE IsDeleted = 0;');

COMMIT TRANSACTION;
GO
