USE MIGASOFT;
GO

/* Lo que la API controla en cada endpoint. Solo se carga por script: un permiso nuevo siempre viene con codigo nuevo.
   Los catalogos de solo lectura (tipos, unidades, alicuotas) no piden permiso: alcanza con estar autenticado. */
CREATE TABLE Permiso
(
	Id INT IDENTITY(1,1) NOT NULL,
	/* Clave estable que usa el codigo de la API. */
	Codigo VARCHAR(50) NOT NULL,
	Descripcion VARCHAR(120) NOT NULL,
	/* Agrupa los permisos en la pantalla de administracion. */
	Modulo VARCHAR(40) NOT NULL,
	Activo BIT NOT NULL CONSTRAINT DF_Permiso_Activo DEFAULT 1,
	CreateUserId INT NOT NULL,
	CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Permiso_CreatedDate DEFAULT SYSUTCDATETIME(),
	UpdatedUserId INT NULL,
	UpdatedDateUtc DATETIME2(3) NULL,
	IsDeleted BIT NOT NULL CONSTRAINT DF_Permiso_IsDeleted DEFAULT 0,
	DeletedUserId INT NULL,
	DeletedDateUtc DATETIME2(3) NULL,

	CONSTRAINT PK_Permiso PRIMARY KEY (Id),

	CONSTRAINT FK_Permiso_CreateUser
	FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Permiso_UpdatedUser
	FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

	CONSTRAINT FK_Permiso_DeletedUser
	FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

	CONSTRAINT CK_Permiso_Codigo
	CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),

	CONSTRAINT CK_Permiso_Descripcion
	CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0),

	CONSTRAINT CK_Permiso_Modulo
	CHECK (LEN(LTRIM(RTRIM(Modulo))) > 0)
)

CREATE UNIQUE INDEX UX_Permiso_Codigo
ON Permiso(Codigo)
WHERE IsDeleted = 0;

GO

/* ----------------------------------------------------------------------------
   SEEDS - un permiso por accion de los modulos que ya tienen API.
   Fila por fila (por Codigo): se pueden agregar permisos y volver a correr el script.
   Despues de agregar uno, correr la semilla de GrupoPermiso para que ADMINISTRADORES lo reciba.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

INSERT INTO Permiso (Codigo, Descripcion, Modulo, CreateUserId)
SELECT v.Codigo, v.Descripcion, v.Modulo, @AuditUserId
FROM (VALUES
	('CLIENTES_VER',                'Consultar clientes',                          'Clientes'),
	('CLIENTES_ALTA',               'Dar de alta clientes',                        'Clientes'),
	('CLIENTES_MODIFICAR',          'Modificar clientes',                          'Clientes'),
	('CLIENTES_BAJA',               'Dar de baja clientes',                        'Clientes'),
	('CUENTAS_CORRIENTES_VER',      'Consultar cuentas corrientes y autorizados',  'Cuentas corrientes'),
	('CUENTAS_CORRIENTES_ALTA',     'Abrir cuentas corrientes y sumar autorizados', 'Cuentas corrientes'),
	('CUENTAS_CORRIENTES_MODIFICAR','Modificar cuentas corrientes y autorizados',  'Cuentas corrientes'),
	('CUENTAS_CORRIENTES_BAJA',     'Cerrar cuentas corrientes y quitar autorizados', 'Cuentas corrientes'),
	('ARTICULOS_VER',               'Consultar articulos',                         'Articulos'),
	('ARTICULOS_ALTA',              'Dar de alta articulos',                       'Articulos'),
	('ARTICULOS_MODIFICAR',         'Modificar articulos',                         'Articulos'),
	('ARTICULOS_BAJA',              'Dar de baja articulos',                       'Articulos'),
	('STOCK_VER',                   'Consultar stock, kardex y movimientos',       'Stock'),
	('STOCK_AJUSTAR',               'Cargar ajustes de stock',                     'Stock'),
	('STOCK_TRANSFERIR',            'Transferir stock entre sucursales',           'Stock'),
	('ENVASES_VER',                 'Consultar envases, su stock y movimientos',   'Envases'),
	('ENVASES_ALTA',                'Dar de alta envases',                         'Envases'),
	('ENVASES_MODIFICAR',           'Modificar envases',                           'Envases'),
	('ENVASES_BAJA',                'Dar de baja envases',                         'Envases'),
	('ENVASES_MOVIMIENTOS',         'Cargar movimientos de envases',               'Envases'),
	('LISTAS_PRECIO_VER',           'Consultar listas de precio y sus precios',    'Listas de precio'),
	('LISTAS_PRECIO_ALTA',          'Dar de alta listas de precio',                'Listas de precio'),
	('LISTAS_PRECIO_MODIFICAR',     'Modificar listas de precio y sus precios',    'Listas de precio'),
	('LISTAS_PRECIO_BAJA',          'Dar de baja listas de precio',                'Listas de precio'),
	('USUARIOS_ADMINISTRAR',        'Administrar usuarios, grupos y permisos',     'Seguridad'),
	/* Consultarlas no pide permiso. El ABM si, y propio: el prefijo de la sucursal define la numeracion interna. */
	('SUCURSALES_ALTA',             'Dar de alta sucursales',                      'Sucursales'),
	('SUCURSALES_MODIFICAR',        'Modificar sucursales',                        'Sucursales'),
	('SUCURSALES_BAJA',             'Dar de baja sucursales',                      'Sucursales'),
	/* Consultarlos no pide permiso. El ABM si, y propio: definen el precio de venta y el interes. */
	('FINANCIACION_ALTA',           'Dar de alta planes y marcas de tarjeta',      'Financiacion'),
	('FINANCIACION_MODIFICAR',      'Modificar planes, marcas y el descuento de cada condicion de venta', 'Financiacion'),
	('FINANCIACION_BAJA',           'Dar de baja planes y marcas de tarjeta',      'Financiacion'),
	/* Emitir incluye el descuento de la condicion de venta. Cambiar el precio o dar otro descuento, no. */
	('COMPROBANTES_VER',            'Consultar comprobantes de venta',             'Facturacion'),
	('COMPROBANTES_EMITIR',         'Emitir facturas',                             'Facturacion'),
	('COMPROBANTES_CAMBIAR_PRECIO', 'Cambiar el precio o dar un descuento al vender', 'Facturacion'),
	('COMPROBANTES_AUTORIZAR',      'Generar codigos para superar el limite de credito o dar un descuento', 'Facturacion'),
	/* Solo para los catalogos de negocio (localidades, tipos de articulo, unidades de medida, etc.). Los de sistema
	   (monedas, categorias y alicuotas de IVA, tipos de movimiento y de ajuste) no tienen ABM: van solo por script. */
	('CATALOGOS_ALTA',              'Dar de alta valores de los catalogos',        'Catalogos'),
	('CATALOGOS_MODIFICAR',         'Modificar valores de los catalogos',          'Catalogos'),
	('CATALOGOS_BAJA',              'Dar de baja valores de los catalogos',        'Catalogos')
) AS v (Codigo, Descripcion, Modulo)
WHERE NOT EXISTS (SELECT 1 FROM Permiso p WHERE p.Codigo = v.Codigo AND p.IsDeleted = 0);
