namespace BizSeguridad.Domain;

/// <summary>Códigos de los permisos que usa el código. Deben existir en la semilla de DataBase/Tablas/Permiso.sql.</summary>
public static class CodigosPermiso
{
    public const string ClientesVer = "CLIENTES_VER";
    public const string ClientesAlta = "CLIENTES_ALTA";
    public const string ClientesModificar = "CLIENTES_MODIFICAR";
    public const string ClientesBaja = "CLIENTES_BAJA";

    /// <summary>Los de cuentas corrientes cubren también a sus autorizados.</summary>
    public const string CuentasCorrientesVer = "CUENTAS_CORRIENTES_VER";
    public const string CuentasCorrientesAlta = "CUENTAS_CORRIENTES_ALTA";
    public const string CuentasCorrientesModificar = "CUENTAS_CORRIENTES_MODIFICAR";
    public const string CuentasCorrientesBaja = "CUENTAS_CORRIENTES_BAJA";

    public const string ArticulosVer = "ARTICULOS_VER";
    public const string ArticulosAlta = "ARTICULOS_ALTA";
    public const string ArticulosModificar = "ARTICULOS_MODIFICAR";
    public const string ArticulosBaja = "ARTICULOS_BAJA";

    /// <summary>Stock general, kardex de artículos y movimientos de stock.</summary>
    public const string StockVer = "STOCK_VER";
    public const string StockAjustar = "STOCK_AJUSTAR";
    public const string StockTransferir = "STOCK_TRANSFERIR";

    /// <summary>Envases, su stock y su kardex.</summary>
    public const string EnvasesVer = "ENVASES_VER";
    public const string EnvasesAlta = "ENVASES_ALTA";
    public const string EnvasesModificar = "ENVASES_MODIFICAR";
    public const string EnvasesBaja = "ENVASES_BAJA";
    public const string EnvasesMovimientos = "ENVASES_MOVIMIENTOS";

    /// <summary>Listas de precio, sus precios y las listas de cada cliente. Los precios y las asignaciones piden MODIFICAR.</summary>
    public const string ListasPrecioVer = "LISTAS_PRECIO_VER";
    public const string ListasPrecioAlta = "LISTAS_PRECIO_ALTA";
    public const string ListasPrecioModificar = "LISTAS_PRECIO_MODIFICAR";
    public const string ListasPrecioBaja = "LISTAS_PRECIO_BAJA";

    /// <summary>ABM de sucursales. Consultarlas no pide permiso.</summary>
    public const string SucursalesAlta = "SUCURSALES_ALTA";
    public const string SucursalesModificar = "SUCURSALES_MODIFICAR";
    public const string SucursalesBaja = "SUCURSALES_BAJA";

    /// <summary>Planes de financiación, marcas de tarjeta y el descuento de cada condición de venta. Consultarlos no pide permiso.</summary>
    public const string FinanciacionAlta = "FINANCIACION_ALTA";
    public const string FinanciacionModificar = "FINANCIACION_MODIFICAR";
    public const string FinanciacionBaja = "FINANCIACION_BAJA";

    /// <summary>Facturas y demás comprobantes de clientes. Cambiar el precio se suma a emitir, no lo reemplaza.</summary>
    public const string ComprobantesVer = "COMPROBANTES_VER";
    public const string ComprobantesEmitir = "COMPROBANTES_EMITIR";
    public const string ComprobantesCambiarPrecio = "COMPROBANTES_CAMBIAR_PRECIO";

    /// <summary>ABM de los catálogos de negocio (hoy, localidades). Los de sistema se cargan solo por script.</summary>
    public const string CatalogosAlta = "CATALOGOS_ALTA";
    public const string CatalogosModificar = "CATALOGOS_MODIFICAR";
    public const string CatalogosBaja = "CATALOGOS_BAJA";

    /// <summary>Administrar usuarios, grupos y permisos. Quien lo tiene efectivo es administrador.</summary>
    public const string UsuariosAdministrar = "USUARIOS_ADMINISTRAR";
}
