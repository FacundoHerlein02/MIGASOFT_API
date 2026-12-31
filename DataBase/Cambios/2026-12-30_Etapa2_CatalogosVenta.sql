/* ============================================================================
   Etapa 2, paso 2 (catalogos de venta): lleva una base existente al esquema de DataBase/Tablas.
   Va despues de 2026-12-30_Etapa2_Facturacion.sql.
   Quita CondicionVenta.DiasVencimiento: el vencimiento lo dice solo el plan. No borra ningun otro dato.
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

/* ---------------------------------------------------------------- CondicionVenta
   Lo que usa una columna recien agregada va en EXEC: en el mismo lote todavia no existe. */
ALTER TABLE CondicionVenta ADD
	Codigo VARCHAR(20) NULL,
	DescuentoPorcentaje DECIMAL(5,2) NOT NULL CONSTRAINT DF_CondicionVenta_DescuentoPorcentaje DEFAULT 0,
	RowVersion ROWVERSION NOT NULL;

EXEC(N'
UPDATE CondicionVenta SET Codigo = CASE Descripcion
	WHEN ''Contado''            THEN ''CONTADO''
	WHEN ''Cuenta Corriente''   THEN ''CUENTA_CORRIENTE''
	WHEN ''Tarjeta de Credito'' THEN ''TARJETA''
END;

/* Una condicion cargada a mano no tiene codigo: hay que decidir que hacer con ella antes de seguir. */
IF EXISTS (SELECT 1 FROM CondicionVenta WHERE Codigo IS NULL)
	THROW 50000, ''Hay condiciones de venta que no son Contado, Cuenta Corriente ni Tarjeta de Credito. No se aplico ningun cambio.'', 1;

ALTER TABLE CondicionVenta ALTER COLUMN Codigo VARCHAR(20) NOT NULL;');

EXEC(N'
ALTER TABLE CondicionVenta ADD
	CONSTRAINT CK_CondicionVenta_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),
	CONSTRAINT CK_CondicionVenta_DescuentoPorcentaje
	CHECK (DescuentoPorcentaje >= 0 AND DescuentoPorcentaje < 100);

CREATE UNIQUE INDEX UX_CondicionVenta_Codigo
ON CondicionVenta(Codigo)
WHERE IsDeleted = 0;');

ALTER TABLE CondicionVenta DROP
	CONSTRAINT CK_CondicionVenta_DiasVencimiento,
	CONSTRAINT DF_CondicionVenta_DiasVencimiento,
	COLUMN DiasVencimiento;

/* ---------------------------------------------------------------- MarcaTarjeta y PlanFinanciacion */
ALTER TABLE MarcaTarjeta ADD RowVersion ROWVERSION NOT NULL;

ALTER TABLE PlanFinanciacion ADD RowVersion ROWVERSION NOT NULL;

/* ---------------------------------------------------------------- Semillas (las mismas de cada tabla) */
INSERT INTO Permiso (Codigo, Descripcion, Modulo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.Modulo, @AuditUserId
FROM (VALUES
	('FINANCIACION_ALTA',      'Dar de alta planes y marcas de tarjeta',                              'Financiacion'),
	('FINANCIACION_MODIFICAR', 'Modificar planes, marcas y el descuento de cada condicion de venta', 'Financiacion'),
	('FINANCIACION_BAJA',      'Dar de baja planes y marcas de tarjeta',                              'Financiacion')
) AS v (Codigo, Descripcion, Modulo)
WHERE NOT EXISTS (SELECT 1 FROM Permiso p WHERE p.Codigo = v.Codigo AND p.IsDeleted = 0);

INSERT INTO GrupoPermiso (GrupoId, PermisoId, CreateUserId)
SELECT g.Id, p.Id, @AuditUserId
FROM Grupo g
CROSS JOIN Permiso p
WHERE g.Codigo = 'ADMINISTRADORES' AND g.IsDeleted = 0 AND p.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM GrupoPermiso gp WHERE gp.GrupoId = g.Id AND gp.PermisoId = p.Id AND gp.IsDeleted = 0);

COMMIT TRANSACTION;
GO
