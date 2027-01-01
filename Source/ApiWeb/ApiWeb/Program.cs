using ApiWeb.Autenticacion;
using ApiWeb.Consola;
using ApiWeb.Contracts.Articulos;
using ApiWeb.Contracts.Catalogos;
using ApiWeb.Contracts.Clientes;
using ApiWeb.Contracts.CuentasCorrientes;
using ApiWeb.Contracts.Envases;
using ApiWeb.Contracts.Facturacion;
using ApiWeb.Contracts.ListasPrecio;
using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Middleware;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using ApiWeb.Time;
using ApiWeb.Validators.Articulos;
using ApiWeb.Validators.Catalogos;
using ApiWeb.Validators.Clientes;
using ApiWeb.Validators.CuentasCorrientes;
using ApiWeb.Validators.Envases;
using ApiWeb.Validators.Facturacion;
using ApiWeb.Validators.ListasPrecio;
using ApiWeb.Validators.Seguridad;
using BizArticulos.Interfaces;
using BizArticulos.UseCases;
using BizCatalogos.Interfaces;
using BizCatalogos.UseCases;
using BizClientes.Entities;
using BizClientes.Interfaces;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.UseCases;
using BizDocumentos.Interfaces;
using BizDocumentos.UseCases;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using BizFacturacion.Interfaces;
using BizFacturacion.UseCases;
using BizImpuestos.Interfaces;
using BizImpuestos.UseCases;
using BizListaPrecio.Interfaces;
using BizListaPrecio.UseCases;
using BizSeguridad.Interfaces;
using BizSeguridad.UseCases;
using DCArticulos.Repository;
using DCCatalogos.Repository;
using DCClientes.Repository;
using DCCore.Persistence.Generated;
using DCCore.Transactions;
using DCCuentasCorrientes.Repository;
using DCDocumentos.Repository;
using DCEnvases.Repository;
using DCFacturacion.Repository;
using DCImpuestos.Repository;
using DCListaPrecio.Repository;
using DCSeguridad.Repository;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
// Las respuestas no dicen qué servidor las da (el header Server: Kestrel solo le sirve a un atacante).
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

// Registro de servicios en el contenedor de DI.

// dependencias---------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Falta configurar 'ConnectionStrings:DefaultConnection'.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
//Configuracion del tiempo---------------------------------------------------------
var zonaArgentinaId = builder.Configuration["ZonaHoraria"]
    ?? throw new InvalidOperationException("Falta configurar 'ZonaHoraria'.");

builder.Services.AddSingleton<TimeProvider>(
    new ZonaHoraria(TimeZoneInfo.FindSystemTimeZoneById(zonaArgentinaId)));

builder.Services.AddScoped<EnvaseRepository>();
builder.Services.AddScoped<IReadOnlyRepository<Envase, int>>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IGenericRepository<Envase>>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IGenericBrowseRepository<Envase>>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IEnvaseRepository>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IReferenciasEnvase, ReferenciasEnvaseRepository>();
builder.Services.AddScoped<AddEnvaseUseCase>();
builder.Services.AddScoped<UpdateEnvaseUseCase>();
builder.Services.AddScoped<DeleteEnvaseUseCase>();
builder.Services.AddScoped<IEnvaseKardexRepository, EnvaseKardexRepository>();
builder.Services.AddScoped<AddMovimientoEnvaseKardexUseCase>();
builder.Services.AddScoped<GetStockEnvasesUseCase<EnvaseStockDTO>>();
builder.Services.AddScoped<GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO>>();
builder.Services.AddScoped<IReadOnlyRepository<EnvaseKardexTipoMov,string>,EnvaseKardexTipoMovRepository>();

builder.Services.AddScoped<ClienteRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IClienteRepository>(sp => sp.GetRequiredService<ClienteRepository>());
builder.Services.AddScoped<IReferenciasCliente, ReferenciasClienteRepository>();
builder.Services.AddScoped<IClienteCuentaCorrienteRepository, ClienteCuentaCorrienteRepository>();
builder.Services.AddScoped<IGenericBrowseRepository<Cliente>>(sp => sp.GetRequiredService<ClienteRepository>());
builder.Services.AddScoped<IRestriccionesBajaCliente, RestriccionesBajaClienteRepository>();
builder.Services.AddScoped<DeleteClienteUseCase>();
builder.Services.AddScoped<UpdateClienteUseCase>();
builder.Services.AddScoped<AddClienteUseCase>();
builder.Services.AddScoped<GetClienteUseCase>();
builder.Services.AddScoped<IEnvaseStockRepository, EnvaseStockRepository>();

// Cuentas corrientes de clientes (el repositorio de cuentas se registra arriba: también lo usan los casos de uso de cliente).
builder.Services.AddScoped<IReferenciasCuentaCorriente, ReferenciasCuentaCorrienteRepository>();
builder.Services.AddScoped<GetCuentaCorrienteUseCase>();
builder.Services.AddScoped<GetCuentasCorrientesClienteUseCase>();
builder.Services.AddScoped<BrowseCuentasCorrientesUseCase>();
builder.Services.AddScoped<BuscarClientesSinCuentaUseCase>();
builder.Services.AddScoped<AddCuentaCorrienteUseCase>();
builder.Services.AddScoped<UpdateCuentaCorrienteUseCase>();
builder.Services.AddScoped<DeleteCuentaCorrienteUseCase>();
builder.Services.AddScoped<ICuotaRepository, CuotaRepository>();
builder.Services.AddScoped<RegistradorDeuda>();

// Autorizados de cuenta corriente.
builder.Services.AddScoped<IAutorizadoCuentaCorrienteRepository, AutorizadoCuentaCorrienteRepository>();
builder.Services.AddScoped<GetAutorizadosCuentaCorrienteUseCase>();
builder.Services.AddScoped<GetAutorizadoCuentaCorrienteUseCase>();
builder.Services.AddScoped<AddAutorizadoCuentaCorrienteUseCase>();
builder.Services.AddScoped<UpdateAutorizadoCuentaCorrienteUseCase>();
builder.Services.AddScoped<DeleteAutorizadoCuentaCorrienteUseCase>();

// Catálogos de artículos e impuestos
builder.Services.AddScoped<ICatalogosArticuloRepository, CatalogosArticuloRepository>();
builder.Services.AddScoped<GetTiposArticuloUseCase>();
builder.Services.AddScoped<GetUnidadesMedidaUseCase>();
builder.Services.AddScoped<IAlicuotaIvaRepository, AlicuotaIvaRepository>();
builder.Services.AddScoped<GetAlicuotasIvaUseCase>();
builder.Services.AddScoped<ICategoriaIvaRepository, CategoriaIvaRepository>();
builder.Services.AddScoped<GetCategoriasIvaUseCase>();

// Catálogos de la ficha del cliente
builder.Services.AddScoped<ICatalogosClienteRepository, CatalogosClienteRepository>();
builder.Services.AddScoped<GetTiposDireccionUseCase>();
builder.Services.AddScoped<GetTiposContactoUseCase>();

// Catálogos transversales: monedas y provincias (solo lectura), sucursales y localidades (con ABM)
builder.Services.AddScoped<ICatalogosGeneralesRepository, CatalogosGeneralesRepository>();
builder.Services.AddScoped<GetMonedasUseCase>();
builder.Services.AddScoped<GetProvinciasUseCase>();
builder.Services.AddScoped<ISucursalRepository, SucursalRepository>();
builder.Services.AddScoped<ValidadorSucursal>();
builder.Services.AddScoped<GetSucursalUseCase>();
builder.Services.AddScoped<GetSucursalesUseCase>();
builder.Services.AddScoped<AddSucursalUseCase>();
builder.Services.AddScoped<UpdateSucursalUseCase>();
builder.Services.AddScoped<DeleteSucursalUseCase>();
builder.Services.AddScoped<IPuntoVentaRepository, PuntoVentaRepository>();
builder.Services.AddScoped<GetPuntoVentaUseCase>();
builder.Services.AddScoped<GetPuntosVentaUseCase>();
builder.Services.AddScoped<AddPuntoVentaUseCase>();
builder.Services.AddScoped<UpdatePuntoVentaUseCase>();
builder.Services.AddScoped<DeletePuntoVentaUseCase>();
builder.Services.AddScoped<ILocalidadRepository, LocalidadRepository>();
builder.Services.AddScoped<GetLocalidadUseCase>();
builder.Services.AddScoped<GetLocalidadesProvinciaUseCase>();
builder.Services.AddScoped<AddLocalidadUseCase>();
builder.Services.AddScoped<UpdateLocalidadUseCase>();
builder.Services.AddScoped<DeleteLocalidadUseCase>();

// Facturación: condiciones de venta (solo cambia el descuento), medios de pago (solo lectura), marcas de tarjeta y planes
builder.Services.AddScoped<ICondicionVentaRepository, CondicionVentaRepository>();
builder.Services.AddScoped<GetCondicionVentaUseCase>();
builder.Services.AddScoped<GetCondicionesVentaUseCase>();
builder.Services.AddScoped<UpdateCondicionVentaUseCase>();
builder.Services.AddScoped<ITipoMedioPagoRepository, TipoMedioPagoRepository>();
builder.Services.AddScoped<GetMediosPagoUseCase>();
builder.Services.AddScoped<IMarcaTarjetaRepository, MarcaTarjetaRepository>();
builder.Services.AddScoped<GetMarcaTarjetaUseCase>();
builder.Services.AddScoped<GetMarcasTarjetaUseCase>();
builder.Services.AddScoped<AddMarcaTarjetaUseCase>();
builder.Services.AddScoped<UpdateMarcaTarjetaUseCase>();
builder.Services.AddScoped<DeleteMarcaTarjetaUseCase>();
builder.Services.AddScoped<IPlanFinanciacionRepository, PlanFinanciacionRepository>();
builder.Services.AddScoped<GetPlanFinanciacionUseCase>();
builder.Services.AddScoped<GetPlanesFinanciacionUseCase>();
builder.Services.AddScoped<AddPlanFinanciacionUseCase>();
builder.Services.AddScoped<UpdatePlanFinanciacionUseCase>();
builder.Services.AddScoped<DeletePlanFinanciacionUseCase>();
// Facturas: usa la numeración, el stock, los precios y las cuentas corrientes de sus módulos
builder.Services.AddSingleton(OpcionesFacturacion.Leer(builder.Configuration));
builder.Services.AddScoped<IReferenciasFactura, ReferenciasFacturaRepository>();
builder.Services.AddScoped<IComprobanteRepository, ComprobanteRepository>();
builder.Services.AddScoped<AddFacturaUseCase>();
builder.Services.AddScoped<GetComprobanteUseCase>();
builder.Services.AddScoped<GetComprobantesUseCase>();

// Listas de precio: cabecera, precios, listas de cada cliente y el precio que paga
builder.Services.AddScoped<IListaPrecioRepository, ListaPrecioRepository>();
builder.Services.AddScoped<IPrecioRepository, PrecioRepository>();
builder.Services.AddScoped<IClienteListaPrecioRepository, ClienteListaPrecioRepository>();
builder.Services.AddScoped<ResolvedorPrecios>();
builder.Services.AddScoped<GetListasPrecioUseCase>();
builder.Services.AddScoped<GetListaPrecioUseCase>();
builder.Services.AddScoped<AddListaPrecioUseCase>();
builder.Services.AddScoped<UpdateListaPrecioUseCase>();
builder.Services.AddScoped<DeleteListaPrecioUseCase>();
builder.Services.AddScoped<GetPreciosListaUseCase>();
builder.Services.AddScoped<AddPreciosUseCase>();
builder.Services.AddScoped<UpdatePreciosUseCase>();
builder.Services.AddScoped<DeletePrecioUseCase>();
builder.Services.AddScoped<GetListasClienteUseCase>();
builder.Services.AddScoped<AddListaClienteUseCase>();
builder.Services.AddScoped<DeleteListaClienteUseCase>();

// Artículos
builder.Services.AddScoped<IArticuloRepository, ArticuloRepository>();
builder.Services.AddScoped<IReferenciasArticulo, ReferenciasArticuloRepository>();
builder.Services.AddScoped<GetArticuloUseCase>();
builder.Services.AddScoped<BrowseArticulosUseCase>();
builder.Services.AddScoped<AddArticuloUseCase>();
builder.Services.AddScoped<UpdateArticuloUseCase>();
builder.Services.AddScoped<DeleteArticuloUseCase>();

// Documentos: numeración automática, reutilizable por todo módulo que emite documentos
builder.Services.AddScoped<IDocumentoRepository, DocumentoRepository>();
builder.Services.AddScoped<EmisorDocumentos>();

// Stock y kardex de artículos
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<IReferenciasMovimientoStock, ReferenciasMovimientoStockRepository>();
builder.Services.AddScoped<IMovimientoStockRepository, MovimientoStockRepository>();
builder.Services.AddScoped<IConsultasStockRepository, ConsultasStockRepository>();
builder.Services.AddScoped<RegistradorStock>();
builder.Services.AddScoped<AddAjusteStockUseCase>();
builder.Services.AddScoped<AddTransferenciaStockUseCase>();
builder.Services.AddScoped<GetMovimientoStockUseCase>();
builder.Services.AddScoped<GetTiposAjusteStockUseCase>();
builder.Services.AddScoped<GetStockArticulosUseCase>();
builder.Services.AddScoped<GetKardexArticulosUseCase>();
// Seguridad: usuarios, grupos y permisos
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IGrupoRepository, GrupoRepository>();
builder.Services.AddScoped<IPermisoRepository, PermisoRepository>();
builder.Services.AddScoped<IEventoSeguridadRepository, EventoSeguridadRepository>();
builder.Services.AddScoped<IBloqueoSeguridad, BloqueoSeguridadSql>();
// Sin estado: una sola instancia para toda la API.
builder.Services.AddSingleton<IHasherClaves, HasherClaves>();
builder.Services.AddScoped<ValidadorAccesos>();
builder.Services.AddScoped<GuardiaAdministradores>();
builder.Services.AddScoped<GetUsuarioUseCase>();
builder.Services.AddScoped<BrowseUsuariosUseCase>();
builder.Services.AddScoped<GetPermisosUsuarioUseCase>();
builder.Services.AddScoped<AddUsuarioUseCase>();
builder.Services.AddScoped<UpdateUsuarioUseCase>();
builder.Services.AddScoped<DeleteUsuarioUseCase>();
builder.Services.AddScoped<GetGrupoUseCase>();
builder.Services.AddScoped<GetGruposUseCase>();
builder.Services.AddScoped<AddGrupoUseCase>();
builder.Services.AddScoped<UpdateGrupoUseCase>();
builder.Services.AddScoped<DeleteGrupoUseCase>();
builder.Services.AddScoped<GetPermisosUseCase>();
// Menú (Opcion): el árbol que ve cada usuario según sus permisos.
builder.Services.AddScoped<IOpcionRepository, OpcionRepository>();
builder.Services.AddScoped<GetMenuUseCase>();
// Sesiones: login, renovación, logout y validación del token en cada request (opciones, JWT y rate limiting en AddAutenticacionMigasoft).
builder.Services.AddAutenticacionMigasoft(builder.Configuration);
// La IP real del cliente detrás de un proxy inverso (ver ProxiesExtensions): la usan el límite de logins y la bitácora.
builder.Services.AddProxiesConfiables(builder.Configuration);
// Topes de cada request: tamaño del body y tiempo máximo (ver LimitesExtensions).
builder.Services.AddLimites(builder.Configuration);
// GET /health para el monitoreo (ver SaludExtensions).
builder.Services.AddSalud();
builder.Services.AddScoped<ISesionRepository, SesionRepository>();
builder.Services.AddScoped<AddSesionUseCase>();
builder.Services.AddScoped<ValidarSesionUseCase>();
builder.Services.AddScoped<AddRenovacionSesionUseCase>();
builder.Services.AddScoped<DeleteSesionUseCase>();
builder.Services.AddScoped<UpdateClaveUseCase>();
builder.Services.AddScoped<AddReseteoClaveUseCase>();
builder.Services.AddScoped<DeleteSesionesUsuarioUseCase>();
// Comandos de consola del servidor (ver ComandosConsola).
builder.Services.AddScoped<AddAdministradorInicialUseCase>();
builder.Services.AddScoped<AddReseteoClaveConsolaUseCase>();

//PRESENTERS
builder.Services.AddScoped<IPresenter<EnvaseStockQueryResult, EnvaseStockDTO>, EnvaseStockPresenter>();
builder.Services.AddScoped<IPresenter<EnvaseKardexMovimientosQueryResult, EnvaseKardexMovimientosDTO>, EnvaseKardexMovimientosPresenter>();

//VALIDADORES-----------------------
builder.Services.AddFluentValidationAutoValidation(); // Implementa el fluentValidation
builder.Services.AddScoped<IValidator<AddEnvaseRequest>, AddEnvaseRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateEnvaseRequest>, UpdateEnvaseRequestValidator>();
builder.Services.AddScoped<IValidator<AddMovimientosKardexRequest>, AddMovimientosKardexRequestValidator>();
builder.Services.AddScoped<IValidator<MovimientoKardexRequest>, MovimientoKardexRequestValidator>();
builder.Services.AddScoped<IValidator<AddClienteRequest>, AddClienteRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateClienteRequest>, UpdateClienteRequestValidator>();
builder.Services.AddScoped<IValidator<AddCuentaCorrienteRequest>, AddCuentaCorrienteRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateCuentaCorrienteRequest>, UpdateCuentaCorrienteRequestValidator>();
builder.Services.AddScoped<IValidator<AddAutorizadoRequest>, AddAutorizadoRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateAutorizadoRequest>, UpdateAutorizadoRequestValidator>();
builder.Services.AddScoped<IValidator<AddArticuloRequest>, AddArticuloRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateArticuloRequest>, UpdateArticuloRequestValidator>();
builder.Services.AddScoped<IValidator<AddAjusteStockRequest>, AddAjusteStockRequestValidator>();
builder.Services.AddScoped<IValidator<AddTransferenciaStockRequest>, AddTransferenciaStockRequestValidator>();
builder.Services.AddScoped<IValidator<AddSucursalRequest>, AddSucursalRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateSucursalRequest>, UpdateSucursalRequestValidator>();
builder.Services.AddScoped<IValidator<AddPuntoVentaRequest>, AddPuntoVentaRequestValidator>();
builder.Services.AddScoped<IValidator<UpdatePuntoVentaRequest>, UpdatePuntoVentaRequestValidator>();
builder.Services.AddScoped<IValidator<AddLocalidadRequest>, AddLocalidadRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateLocalidadRequest>, UpdateLocalidadRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateCondicionVentaRequest>, UpdateCondicionVentaRequestValidator>();
builder.Services.AddScoped<IValidator<AddMarcaTarjetaRequest>, AddMarcaTarjetaRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateMarcaTarjetaRequest>, UpdateMarcaTarjetaRequestValidator>();
builder.Services.AddScoped<IValidator<AddPlanFinanciacionRequest>, AddPlanFinanciacionRequestValidator>();
builder.Services.AddScoped<IValidator<UpdatePlanFinanciacionRequest>, UpdatePlanFinanciacionRequestValidator>();
builder.Services.AddScoped<IValidator<AddFacturaRequest>, AddFacturaRequestValidator>();
builder.Services.AddScoped<IValidator<AddListaPrecioRequest>, AddListaPrecioRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateListaPrecioRequest>, UpdateListaPrecioRequestValidator>();
builder.Services.AddScoped<IValidator<AddPreciosRequest>, AddPreciosRequestValidator>();
builder.Services.AddScoped<IValidator<UpdatePreciosRequest>, UpdatePreciosRequestValidator>();
builder.Services.AddScoped<IValidator<AddListaClienteRequest>, AddListaClienteRequestValidator>();
builder.Services.AddScoped<IValidator<AddUsuarioRequest>, AddUsuarioRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateUsuarioRequest>, UpdateUsuarioRequestValidator>();
builder.Services.AddScoped<IValidator<AddGrupoRequest>, AddGrupoRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateGrupoRequest>, UpdateGrupoRequestValidator>();
builder.Services.AddScoped<IValidator<AddSesionRequest>, AddSesionRequestValidator>();
builder.Services.AddScoped<IValidator<AddRenovacionSesionRequest>, AddRenovacionSesionRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateClaveRequest>, UpdateClaveRequestValidator>();
//-------------------------------------------------------------------------------------------

//Serilog Log en txt
// Cada host con su logger, sin tocar el Log.Logger estático (nadie lo usa): si no, al cerrarse un host se cierra el
// logger de todos (pasa en los tests, que levantan varias instancias de la API en el mismo proceso).
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext(), preserveStaticLogger: true);


// Con una clave temporal (DebeCambiarClave), el token solo sirve para cambiarla: ver RestriccionClaveTemporalFilter.
builder.Services.AddControllers(options => options.Filters.Add<RestriccionClaveTemporalFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {        
        options.InvalidModelStateResponseFactory = context =>
        {
            var errores = context.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .SelectMany(kv => kv.Value!.Errors.Select(e =>
                    Errors.Generales.SolicitudInvalida.ToApiError(kv.Key)))
                .ToList();

            return new BadRequestObjectResult(new ApiResponse<object>
            {
                IsSuccess = false,
                Message = Errors.Generales.SolicitudInvalida.Message,
                Errors = errores
            });
        };
    });


builder.Services.AddEndpointsApiExplorer();
// Muestra en Swagger los /// <summary> de controllers y acciones (el XML lo genera Directory.Build.props).
builder.Services.AddSwaggerGen(options =>
{
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ApiWeb.xml"), includeControllerXmlComments: true);
    options.AddTokenBearer();
});

var app = builder.Build();

// Comandos de consola (crear-admin, resetear-clave): corren y salen sin levantar el servidor web.
if (ComandosConsola.EsComando(args))
    return await ComandosConsola.EjecutarAsync(args, app.Services, Console.Out, Console.Error, CancellationToken.None);

// Primero: todo lo que sigue (log de errores, redirección a HTTPS, límite de logins) ve la IP y el esquema del cliente.
app.UseForwardedHeaders();
app.UseEncabezadosSeguridad(app.Environment);
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseLimites();

// Configuración del pipeline HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapSalud();

app.Run();
return ComandosConsola.Ok;
