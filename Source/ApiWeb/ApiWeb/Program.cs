using ApiWeb.Contracts.Articulos;
using ApiWeb.Contracts.Clientes;
using ApiWeb.Contracts.CuentasCorrientes;
using ApiWeb.Contracts.Envases;
using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Middleware;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using ApiWeb.Time;
using ApiWeb.Validators.Articulos;
using ApiWeb.Validators.Clientes;
using ApiWeb.Validators.CuentasCorrientes;
using ApiWeb.Validators.Envases;
using ApiWeb.Validators.Seguridad;
using BizArticulos.Interfaces;
using BizArticulos.UseCases;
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
using BizImpuestos.Interfaces;
using BizImpuestos.UseCases;
using BizSeguridad.Interfaces;
using BizSeguridad.UseCases;
using DCArticulos.Repository;
using DCClientes.Repository;
using DCCore.Persistence.Generated;
using DCCore.Transactions;
using DCCuentasCorrientes.Repository;
using DCDocumentos.Repository;
using DCEnvases.Repository;
using DCImpuestos.Repository;
using DCSeguridad.Repository;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddScoped<IValidator<AddUsuarioRequest>, AddUsuarioRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateUsuarioRequest>, UpdateUsuarioRequestValidator>();
builder.Services.AddScoped<IValidator<AddGrupoRequest>, AddGrupoRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateGrupoRequest>, UpdateGrupoRequestValidator>();
//-------------------------------------------------------------------------------------------

//Serilog Log en txt
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());


builder.Services.AddControllers()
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
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ApiWeb.xml"), includeControllerXmlComments: true));

var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configuración del pipeline HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
