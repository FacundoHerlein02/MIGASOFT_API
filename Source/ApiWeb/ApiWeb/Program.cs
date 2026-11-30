using ApiWeb.Contracts.Clientes;
using ApiWeb.Contracts.CuentasCorrientes;
using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Middleware;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using ApiWeb.Time;
using ApiWeb.Validators.Clientes;
using ApiWeb.Validators.CuentasCorrientes;
using ApiWeb.Validators.Envases;
using BizClientes.Entities;
using BizClientes.Interfaces;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.UseCases;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using DCClientes.Repository;
using DCCore.Persistence.Generated;
using DCCore.Transactions;
using DCCuentasCorrientes.Repository;
using DCEnvases.Repository;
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
