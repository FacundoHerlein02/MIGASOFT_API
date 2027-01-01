/* ============================================================================
   Etapa 2, paso 4 (venta a cuenta corriente y codigos de autorizacion): lleva una base existente al esquema de
   DataBase/Tablas. Va despues de 2026-12-31_Etapa2_CategoriasIVA.sql.
   No borra datos. Los renglones ya emitidos quedan marcados: con articulo, A; sin articulo, I, porque hasta ahora
   el unico renglon sin articulo que emite la API es el interes de la tarjeta.
   Es todo o nada: si algo falla, no queda ningun cambio aplicado.
   Se corre una sola vez; una base creada desde cero con DataBase/Tablas no lo necesita.
   Despues: scaffold (Documentacion/DbFirst_Scaffold.txt), antes de tocar el codigo.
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

/* Ningun codigo genera autorizaciones todavia. Una cargada a mano no dice de que cuenta es ni cuanto se uso. */
IF EXISTS (SELECT 1 FROM AutorizacionVenta)
	THROW 50000, 'Ya hay autorizaciones cargadas: hay que completar su cuenta y lo usado a mano antes de seguir. No se aplico ningun cambio.', 1;

/* ---------------------------------------------------------------- ComprobanteDetalle */
/* El valor inicial es solo para poder agregar la columna: se completa abajo y no queda como DEFAULT. */
ALTER TABLE ComprobanteDetalle ADD
	TipoRenglon CHAR(1) NOT NULL CONSTRAINT DF_ComprobanteDetalle_Provisorio DEFAULT 'A';

/* Lo que usa una columna recien agregada va en EXEC: en el mismo lote todavia no existe. */
EXEC(N'
UPDATE ComprobanteDetalle SET TipoRenglon = ''I'' WHERE ArticuloId IS NULL;

ALTER TABLE ComprobanteDetalle ADD
	CONSTRAINT CK_ComprobanteDetalle_TipoRenglon
	CHECK (
		(TipoRenglon = ''A'' AND ArticuloId IS NOT NULL)
		OR
		(TipoRenglon IN (''I'', ''C'') AND ArticuloId IS NULL)
	);');

ALTER TABLE ComprobanteDetalle DROP CONSTRAINT DF_ComprobanteDetalle_Provisorio;

/* ---------------------------------------------------------------- AutorizacionVenta */
DROP INDEX IX_AutorizacionVenta_Cliente_SinUsar ON AutorizacionVenta;
ALTER TABLE AutorizacionVenta DROP
	CONSTRAINT CK_AutorizacionVenta_Tope,
	CONSTRAINT CK_AutorizacionVenta_Uso;

ALTER TABLE AutorizacionVenta ADD
	ClienteCuentaCorrienteId INT NULL,
	ImporteUsado DECIMAL(18,2) NULL,
	PorcentajeUsado DECIMAL(5,2) NULL,
	AnuladoUserId INT NULL,
	AnuladoDateUtc DATETIME2(3) NULL;

EXEC(N'
ALTER TABLE AutorizacionVenta ADD
	CONSTRAINT FK_AutorizacionVenta_AnuladoUser
	FOREIGN KEY (AnuladoUserId) REFERENCES Usuario(Id),
	CONSTRAINT FK_AutorizacionVenta_Cuenta
	FOREIGN KEY (ClienteCuentaCorrienteId) REFERENCES ClienteCuentaCorriente(Id),
	CONSTRAINT CK_AutorizacionVenta_Tope
	CHECK (
		(Motivo = ''LIMITE_CREDITO'' AND ClienteCuentaCorrienteId IS NOT NULL
		 AND ImporteMaximo IS NOT NULL AND ImporteMaximo > 0 AND PorcentajeMaximo IS NULL)
		OR
		(Motivo = ''DESCUENTO'' AND ClienteCuentaCorrienteId IS NULL
		 AND PorcentajeMaximo IS NOT NULL AND PorcentajeMaximo > 0 AND PorcentajeMaximo <= 100 AND ImporteMaximo IS NULL)
	),
	CONSTRAINT CK_AutorizacionVenta_Uso
	CHECK (
		   (ComprobanteId IS NULL AND UsadoUserId IS NULL AND UsadoDateUtc IS NULL
		    AND ImporteUsado IS NULL AND PorcentajeUsado IS NULL)
		OR (ComprobanteId IS NOT NULL AND UsadoUserId IS NOT NULL AND UsadoDateUtc IS NOT NULL
		    AND (
		           (Motivo = ''LIMITE_CREDITO'' AND ImporteUsado IS NOT NULL AND ImporteUsado > 0
		            AND ImporteUsado <= ImporteMaximo AND PorcentajeUsado IS NULL)
		        OR (Motivo = ''DESCUENTO'' AND PorcentajeUsado IS NOT NULL AND PorcentajeUsado > 0
		            AND PorcentajeUsado <= PorcentajeMaximo AND ImporteUsado IS NULL)
		    ))
	),
	CONSTRAINT CK_AutorizacionVenta_Anulacion
	CHECK (
		   (AnuladoUserId IS NULL AND AnuladoDateUtc IS NULL)
		OR (AnuladoUserId IS NOT NULL AND AnuladoDateUtc IS NOT NULL AND ComprobanteId IS NULL)
	);

CREATE INDEX IX_AutorizacionVenta_Cliente_SinUsar
ON AutorizacionVenta(ClienteId, Motivo, ExpiraDateUtc)
WHERE ComprobanteId IS NULL AND AnuladoDateUtc IS NULL;');

/* ---------------------------------------------------------------- Tabla nueva */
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

/* ---------------------------------------------------------------- Semillas (las mismas de cada tabla) */
INSERT INTO Permiso (Codigo, Descripcion, Modulo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.Modulo, @AuditUserId
FROM (VALUES
	('COMPROBANTES_AUTORIZAR',      'Generar codigos para superar el limite de credito o dar un descuento', 'Facturacion')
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
