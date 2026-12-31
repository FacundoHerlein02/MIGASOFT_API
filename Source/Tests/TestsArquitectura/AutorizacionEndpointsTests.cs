using System.Reflection;
using ApiWeb.Autenticacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace TestsArquitectura;

/// <summary>
/// Autorización de los endpoints (AGENTS.md §4, "Autorización"): toda acción declara qué exige, y lo que declara es
/// exactamente lo que dice esta tabla. Un endpoint nuevo deja este test en rojo hasta que se agrega acá con su permiso.
/// </summary>
public class AutorizacionEndpointsTests
{
    // Anónimo: solo el login y la renovación (todavía no hay token). Token: lo propio del usuario y los catálogos de
    // solo lectura, que llenan los combos de cualquier pantalla. El resto, el permiso del módulo.
    private const string Anonimo = "anónimo";
    private const string Token = "token";

    private static readonly Dictionary<string, string> Esperado = new()
    {
        ["AddSesion"] = Anonimo,
        ["AddRenovacionSesion"] = Anonimo,
        ["GetSesionActual"] = Token,
        ["DeleteSesionActual"] = Token,
        ["UpdateClaveUsuarioActual"] = Token,
        ["GetMenuUsuarioActual"] = Token,

        ["ListTiposArticulo"] = Token,
        ["ListUnidadesMedida"] = Token,
        ["ListAlicuotasIva"] = Token,
        ["GetTipoMovimientoEnvase"] = Token,
        ["ListTiposMovimientoEnvase"] = Token,
        ["ListTiposAjusteStock"] = Token,
        ["ListMonedas"] = Token,
        ["ListCategoriasIva"] = Token,
        ["ListTiposDireccion"] = Token,
        ["ListTiposContacto"] = Token,
        ["ListProvincias"] = Token,

        ["ListLocalidadesProvincia"] = Token,
        ["GetLocalidad"] = Token,
        ["AddLocalidad"] = "CATALOGOS_ALTA",
        ["UpdateLocalidad"] = "CATALOGOS_MODIFICAR",
        ["DeleteLocalidad"] = "CATALOGOS_BAJA",

        ["ListSucursales"] = Token,
        ["GetSucursal"] = Token,
        ["AddSucursal"] = "SUCURSALES_ALTA",
        ["UpdateSucursal"] = "SUCURSALES_MODIFICAR",
        ["DeleteSucursal"] = "SUCURSALES_BAJA",
        ["ListPuntosVenta"] = Token,
        ["GetPuntoVenta"] = Token,
        ["AddPuntoVenta"] = "SUCURSALES_ALTA",
        ["UpdatePuntoVenta"] = "SUCURSALES_MODIFICAR",
        ["DeletePuntoVenta"] = "SUCURSALES_BAJA",

        ["AddFactura"] = "COMPROBANTES_EMITIR",
        ["GetComprobante"] = "COMPROBANTES_VER",
        ["ListComprobantes"] = "COMPROBANTES_VER",

        ["ListCondicionesVenta"] = Token,
        ["GetCondicionVenta"] = Token,
        ["UpdateCondicionVenta"] = "FINANCIACION_MODIFICAR",
        ["ListMediosPago"] = Token,
        ["ListMarcasTarjeta"] = Token,
        ["GetMarcaTarjeta"] = Token,
        ["AddMarcaTarjeta"] = "FINANCIACION_ALTA",
        ["UpdateMarcaTarjeta"] = "FINANCIACION_MODIFICAR",
        ["DeleteMarcaTarjeta"] = "FINANCIACION_BAJA",
        ["ListPlanesFinanciacion"] = Token,
        ["GetPlanFinanciacion"] = Token,
        ["AddPlanFinanciacion"] = "FINANCIACION_ALTA",
        ["UpdatePlanFinanciacion"] = "FINANCIACION_MODIFICAR",
        ["DeletePlanFinanciacion"] = "FINANCIACION_BAJA",

        ["GetCliente"] = "CLIENTES_VER",
        ["SearchClientes"] = "CLIENTES_VER",
        ["AddCliente"] = "CLIENTES_ALTA",
        ["UpdateCliente"] = "CLIENTES_MODIFICAR",
        ["DeleteCliente"] = "CLIENTES_BAJA",

        ["GetCuentaCorriente"] = "CUENTAS_CORRIENTES_VER",
        ["ListCuentasCorrientesCliente"] = "CUENTAS_CORRIENTES_VER",
        ["SearchCuentasCorrientes"] = "CUENTAS_CORRIENTES_VER",
        ["SearchClientesSinCuentaCorriente"] = "CUENTAS_CORRIENTES_VER",
        ["AddCuentaCorriente"] = "CUENTAS_CORRIENTES_ALTA",
        ["UpdateCuentaCorriente"] = "CUENTAS_CORRIENTES_MODIFICAR",
        ["DeleteCuentaCorriente"] = "CUENTAS_CORRIENTES_BAJA",
        ["ListAutorizadosCuentaCorriente"] = "CUENTAS_CORRIENTES_VER",
        ["GetAutorizadoCuentaCorriente"] = "CUENTAS_CORRIENTES_VER",
        ["AddAutorizadoCuentaCorriente"] = "CUENTAS_CORRIENTES_ALTA",
        ["UpdateAutorizadoCuentaCorriente"] = "CUENTAS_CORRIENTES_MODIFICAR",
        ["DeleteAutorizadoCuentaCorriente"] = "CUENTAS_CORRIENTES_BAJA",

        ["GetArticulo"] = "ARTICULOS_VER",
        ["SearchArticulos"] = "ARTICULOS_VER",
        ["AddArticulo"] = "ARTICULOS_ALTA",
        ["UpdateArticulo"] = "ARTICULOS_MODIFICAR",
        ["DeleteArticulo"] = "ARTICULOS_BAJA",

        ["ListStockArticulos"] = "STOCK_VER",
        ["ListKardexArticulos"] = "STOCK_VER",
        ["GetMovimientoStock"] = "STOCK_VER",
        ["AddMovimientoStock"] = "STOCK_AJUSTAR",
        ["AddTransferenciaStock"] = "STOCK_TRANSFERIR",

        ["GetEnvase"] = "ENVASES_VER",
        ["ListEnvases"] = "ENVASES_VER",
        ["SearchEnvases"] = "ENVASES_VER",
        ["ListStockEnvases"] = "ENVASES_VER",
        ["AddEnvase"] = "ENVASES_ALTA",
        ["UpdateEnvase"] = "ENVASES_MODIFICAR",
        ["DeleteEnvase"] = "ENVASES_BAJA",
        ["GetMovimientoEnvase"] = "ENVASES_VER",
        ["ListMovimientosEnvases"] = "ENVASES_VER",
        ["ListMovimientosEnvasesCliente"] = "ENVASES_VER",
        ["AddMovimientosEnvases"] = "ENVASES_MOVIMIENTOS",

        ["ListListasPrecio"] = "LISTAS_PRECIO_VER",
        ["GetListaPrecio"] = "LISTAS_PRECIO_VER",
        ["AddListaPrecio"] = "LISTAS_PRECIO_ALTA",
        ["UpdateListaPrecio"] = "LISTAS_PRECIO_MODIFICAR",
        ["DeleteListaPrecio"] = "LISTAS_PRECIO_BAJA",
        ["ListPreciosLista"] = "LISTAS_PRECIO_VER",
        ["AddPreciosLista"] = "LISTAS_PRECIO_MODIFICAR",
        ["UpdatePreciosLista"] = "LISTAS_PRECIO_MODIFICAR",
        ["DeletePrecioLista"] = "LISTAS_PRECIO_MODIFICAR",
        ["ListListasPrecioCliente"] = "LISTAS_PRECIO_VER",
        ["AddListaPrecioCliente"] = "LISTAS_PRECIO_MODIFICAR",
        ["DeleteListaPrecioCliente"] = "LISTAS_PRECIO_MODIFICAR",
        ["ListPreciosCliente"] = "LISTAS_PRECIO_VER",

        ["GetUsuario"] = "USUARIOS_ADMINISTRAR",
        ["SearchUsuarios"] = "USUARIOS_ADMINISTRAR",
        ["ListPermisosUsuario"] = "USUARIOS_ADMINISTRAR",
        ["AddUsuario"] = "USUARIOS_ADMINISTRAR",
        ["UpdateUsuario"] = "USUARIOS_ADMINISTRAR",
        ["DeleteUsuario"] = "USUARIOS_ADMINISTRAR",
        ["AddReseteoClave"] = "USUARIOS_ADMINISTRAR",
        ["DeleteSesionesUsuario"] = "USUARIOS_ADMINISTRAR",
        ["GetGrupo"] = "USUARIOS_ADMINISTRAR",
        ["ListGrupos"] = "USUARIOS_ADMINISTRAR",
        ["AddGrupo"] = "USUARIOS_ADMINISTRAR",
        ["UpdateGrupo"] = "USUARIOS_ADMINISTRAR",
        ["DeleteGrupo"] = "USUARIOS_ADMINISTRAR",
        ["ListPermisos"] = "USUARIOS_ADMINISTRAR",
    };

    private static readonly (string Nombre, string Declarado)[] Acciones = [.. Ensamblados.ApiWeb.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>().Select(h => (h.Name ?? m.Name, Declarado(m))))];

    /// <summary>Lo que declara la acción junto con su controller: anónimo, solo token, sus permisos o una contradicción.</summary>
    private static string Declarado(MethodInfo accion)
    {
        var atributos = accion.GetCustomAttributes(inherit: true).Concat(accion.DeclaringType!.GetCustomAttributes(inherit: true)).ToList();
        var permisos = atributos.OfType<RequierePermisoAttribute>().Select(a => a.Permiso).Distinct().Order().ToList();
        var anonimo = atributos.OfType<IAllowAnonymous>().Any();

        if (anonimo && (permisos.Count > 0 || atributos.Any(a => a.GetType() == typeof(AuthorizeAttribute))))
            return "contradicción: [AllowAnonymous] anula los demás atributos";
        if (anonimo)
            return Anonimo;
        if (permisos.Count > 0)
            return string.Join(", ", permisos);
        return atributos.Any(a => a.GetType() == typeof(AuthorizeAttribute)) ? Token : "sin declarar";
    }

    [Fact]
    public void Toda_accion_declara_lo_que_exige_y_coincide_con_la_tabla()
    {
        var distintas = Acciones
            .Where(a => !Esperado.TryGetValue(a.Nombre, out var esperado) || esperado != a.Declarado)
            .Select(a => $"{a.Nombre}: declara '{a.Declarado}', la tabla dice '{Esperado.GetValueOrDefault(a.Nombre, "(no está)")}'");

        distintas.ShouldBeEmpty("cada acción lleva [RequierePermiso], [Authorize] (solo token) o [AllowAnonymous], y figura en la tabla");
    }

    [Fact]
    public void La_tabla_no_tiene_acciones_que_ya_no_existen()
    {
        var sobrantes = Esperado.Keys.Except(Acciones.Select(a => a.Nombre));

        sobrantes.ShouldBeEmpty();
    }

    [Fact]
    public void Todo_metodo_publico_de_un_controller_es_una_accion_con_verbo()
    {
        // MVC expone un método público sin verbo para cualquier método HTTP, y la tabla de arriba no lo ve: quedaría
        // con token pero sin permiso. Un helper público lleva [NonAction].
        var sinVerbo = Ensamblados.ApiWeb.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null
                && !m.GetCustomAttributes<HttpMethodAttribute>().Any())
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}");

        sinVerbo.ShouldBeEmpty();
    }
}
