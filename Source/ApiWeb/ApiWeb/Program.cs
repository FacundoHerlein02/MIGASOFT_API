using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Middleware;
using ApiWeb.Responses;
using ApiWeb.Time;
using ApiWeb.Validators.Clientes;
using ApiWeb.Validators.Envases;
using BizClientes.Entities;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using DCClientes.Repository;
using DCCore.Persistence.Generated;
using DCEnvases.DTO;
using DCEnvases.Presenters;
using DCEnvases.Repository;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// dependencias---------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
//Configuracion del tiempo---------------------------------------------------------
var zonaArgentinaId = builder.Configuration["ZonaHoraria"]
    ?? throw new InvalidOperationException("Falta configurar 'ZonaHoraria'.");

builder.Services.AddSingleton<TimeProvider>(
    new ZonaHoraria(TimeZoneInfo.FindSystemTimeZoneById(zonaArgentinaId)));

builder.Services.AddScoped<EnvaseRepository>();
builder.Services.AddScoped<IRepository<Envase>>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IEnvaseBrowseRepository<Envase>>(sp => sp.GetRequiredService<EnvaseRepository>());
builder.Services.AddScoped<IEnvaseKardexRepository, EnvaseKardexRepository>();
builder.Services.AddScoped<AddMovimientoEnvaseKardexUseCase<EnvaseKardex>>();
builder.Services.AddScoped<IReadOnlyRepository<EnvaseKardexTipoMov,string>,EnvaseKardexTipoMovRepository>();

builder.Services.AddScoped<ClienteRepository>();
builder.Services.AddScoped<IGenericBrowseRepository<Cliente>>(sp => sp.GetRequiredService<ClienteRepository>());
builder.Services.AddScoped<IGenericRepository<Cliente>>(sp => sp.GetRequiredService<ClienteRepository>());
builder.Services.AddScoped<UpdateClienteUseCase>();
builder.Services.AddScoped<AddClienteUseCase>();
builder.Services.AddScoped<IEnvaseStockRepository, EnvaseStockRepository>();

//PRESENTERS
builder.Services.AddScoped<IEnvasesPresenter<EnvaseStockQueryResult, EnvaseStockDTO>, EnvaseStockPresenter>();
builder.Services.AddScoped<IEnvasesPresenter<EnvaseKardexMovimientosQueryResult, EnvaseKardexMovimientosDTO>, EnvaseKardexMovimientosPresenter>();

//VALIDADORES-----------------------
builder.Services.AddFluentValidationAutoValidation(); // Implementa el fluentValidation
builder.Services.AddScoped<IValidator<Envase>, EnvaseValidator>();
builder.Services.AddScoped<IValidator<AddMovimientosKardexRequest>, AddMovimientosKardexRequestValidator>();
builder.Services.AddScoped<IValidator<EnvaseKardex>, EnvaseKardexValidator>();
builder.Services.AddScoped<IValidator<Cliente>, ClienteValidator>();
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
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
