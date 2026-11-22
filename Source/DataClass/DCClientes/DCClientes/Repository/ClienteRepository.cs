using BizClientes.Entities;
using BizClientes.Interfaces;
using BizClientes.QueryResults;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Entities;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;
namespace DCClientes.Repository;

public class ClienteRepository : IGenericRepository<Cliente>, IGenericBrowseRepository<Cliente>, IClienteRepository
{
    private const string IndiceUnicoCuit = "UX_Cliente_CUIT";
    private const string IndiceUnicoCodigo = "UX_Cliente_Codigo";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    public ClienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    // Lo exige IGenericRepository<Cliente>: delega en el alta completa, sin direcciones ni contactos.
    public Task<Result<Cliente>> AddAsync(Cliente cliente, CancellationToken ct) =>
        AddAsync(cliente.CreateUserId, cliente, [], [], ct);

    /// <summary>
    /// Guarda el cliente con sus direcciones y contactos en un único SaveChanges: EF inserta primero
    /// el cliente y completa el ClienteId de los hijos. Un CUIT o código duplicado se informa como 409.
    /// </summary>
    public async Task<Result<Cliente>> AddAsync(
       int userId,
       Cliente cliente,
       IReadOnlyList<ClienteDireccion> direcciones,
       IReadOnlyList<ClienteContacto> contactos,
       CancellationToken ct)
    {
        var ahoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var model = new Models.Cliente
        {
            Codigo = cliente.Codigo,
            CUIT = cliente.CUIT,
            RazonSocial = cliente.RazonSocial,
            NombreFantasia = cliente.NombreFantasia,
            CategoriaIVAId = cliente.CategoriaIVAId,
            FechaNacimiento = cliente.FechaNacimiento,
            Observaciones = cliente.Observaciones,
            Activo = cliente.Activo,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc,
            ClienteDireccion = [.. direcciones.Select(d => new Models.ClienteDireccion
            {
                TipoDireccionId = d.TipoDireccionId,
                Calle = d.Calle,
                Numero = d.Numero,
                Piso = d.Piso,
                Depto = d.Depto,
                Torre = d.Torre,
                Sector = d.Sector,
                Manzana = d.Manzana,
                CodigoPostal = d.CodigoPostal,
                LocalidadId = d.LocalidadId,
                Observaciones = d.Observaciones,
                EsPrincipal = d.EsPrincipal,
                CreateUserId = userId,
                CreatedDateUtc = ahoraUtc
            })],
            ClienteContacto = [.. contactos.Select(c => new Models.ClienteContacto
            {
                TipoContactoId = c.TipoContactoId,
                Valor = c.Valor,
                ValorNormalizado = c.ValorNormalizado,
                EsPrincipal = c.EsPrincipal,
                CreateUserId = userId,
                CreatedDateUtc = ahoraUtc
            })]
        };

        _dbContext.Cliente.Add(model);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ErrorPorIndiceUnico(ex) is { } error)
        {
            return Result<Cliente>.Failure(error);
        }

        cliente.Id = model.Id;
        cliente.CreateUserId = userId;
        cliente.CreatedDateUtc = ahoraUtc;
        cliente.RowVersion = model.RowVersion;  // EF la relee después del INSERT
        return Result<Cliente>.Success(cliente);
    }

    /// <summary>
    /// Lee el agregado con cuatro consultas proyectadas (sin tracking). Van en secuencia porque un
    /// DbContext no admite consultas en paralelo. Un cliente borrado se trata como inexistente.
    /// </summary>
    public async Task<Result<ClienteDetalle>> GetDetalleAsync(int clienteId, CancellationToken ct)
    {
        var cliente = await _dbContext.Cliente
            .Where(c => c.Id == clienteId && !c.IsDeleted)
            .Select(c => new Cliente
            {
                Id = c.Id,
                Codigo = c.Codigo,
                CUIT = c.CUIT,
                RazonSocial = c.RazonSocial,
                NombreFantasia = c.NombreFantasia,
                CategoriaIVAId = c.CategoriaIVAId,
                FechaNacimiento = c.FechaNacimiento,
                Observaciones = c.Observaciones,
                Activo = c.Activo,
                CreateUserId = c.CreateUserId,
                CreatedDateUtc = c.CreatedDateUtc,
                UpdatedUserId = c.UpdatedUserId,
                UpdatedDateUtc = c.UpdatedDateUtc,
                RowVersion = c.RowVersion
            })
            .FirstOrDefaultAsync(ct);

        if (cliente is null)
            return Result<ClienteDetalle>.Failure(Errors.Clientes.NoEncontrado);

        // Las principales primero, para que la UI las muestre arriba.
        var direcciones = await _dbContext.ClienteDireccion
            .Where(d => d.ClienteId == clienteId && !d.IsDeleted)
            .OrderByDescending(d => d.EsPrincipal).ThenBy(d => d.Id)
            .Select(d => new ClienteDireccion
            {
                Id = d.Id,
                ClienteId = d.ClienteId,
                TipoDireccionId = d.TipoDireccionId,
                Calle = d.Calle,
                Numero = d.Numero,
                Piso = d.Piso,
                Depto = d.Depto,
                Torre = d.Torre,
                Sector = d.Sector,
                Manzana = d.Manzana,
                CodigoPostal = d.CodigoPostal,
                LocalidadId = d.LocalidadId,
                Observaciones = d.Observaciones,
                EsPrincipal = d.EsPrincipal
            })
            .ToListAsync(ct);

        var contactos = await _dbContext.ClienteContacto
            .Where(c => c.ClienteId == clienteId && !c.IsDeleted)
            .OrderByDescending(c => c.EsPrincipal).ThenBy(c => c.Id)
            .Select(c => new ClienteContacto
            {
                Id = c.Id,
                ClienteId = c.ClienteId,
                TipoContactoId = c.TipoContactoId,
                Valor = c.Valor,
                ValorNormalizado = c.ValorNormalizado,
                EsPrincipal = c.EsPrincipal
            })
            .ToListAsync(ct);

        var cuentas = await _dbContext.ClienteCuentaCorriente
            .Where(cc => cc.ClienteId == clienteId && !cc.IsDeleted)
            .OrderBy(cc => cc.Id)
            .Select(cc => new ClienteCuentaCorriente
            {
                Id = cc.Id,
                ClienteId = cc.ClienteId,
                MonedaId = cc.MonedaId,
                LimiteCredito = cc.LimiteCredito,
                Observaciones = cc.Observaciones,
                Activo = cc.Activo
            })
            .ToListAsync(ct);

        return Result<ClienteDetalle>.Success(new ClienteDetalle(cliente, direcciones, contactos, cuentas));
    }

    private static AppError? ErrorPorIndiceUnico(DbUpdateException ex)
    {
        if (ex.InnerException is not SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql)
            return null;

        if (sql.Message.Contains(IndiceUnicoCuit))
            return Errors.Clientes.CuitDuplicado;

        if (sql.Message.Contains(IndiceUnicoCodigo))
            return Errors.Clientes.CodigoDuplicado;

        return null;
    }

    public async Task<IEnumerable<Cliente>> BrowseAsync(string text, int limit,CancellationToken ct)
    {
        return await _dbContext.Cliente
            .Where(c=> c.RazonSocial.Contains(text) || c.CUIT.Contains(text))
            .OrderBy(c=>c.RazonSocial)
            .Take(limit)
            .Select(c=> new Cliente
            {
                Id = c.Id,
                CUIT = c.CUIT,
                RazonSocial = c.RazonSocial
            })
            .ToArrayAsync(ct);
    }
   
    public async Task<Result<Cliente>> UpdateAsync(Cliente cliente, CancellationToken ct)
    {
        var row = await _dbContext.Cliente.FindAsync(new object[] { cliente.Id }, ct);

        if (row is null)
            return Result<Cliente>.Failure(Errors.Clientes.NoEncontrado);

        // Solo lo que el PUT puede cambiar. Lo que no está acá, no se toca.
        row.Codigo = cliente.Codigo;
        row.CUIT = cliente.CUIT;
        row.RazonSocial = cliente.RazonSocial;
        row.CategoriaIVAId = cliente.CategoriaIVAId;
        row.FechaNacimiento = cliente.FechaNacimiento;            
        row.Activo = cliente.Activo;
        row.UpdatedUserId = cliente.UpdatedUserId;
        row.UpdatedDateUtc = cliente.UpdatedDateUtc;  // lo setea el UseCase

        await _dbContext.SaveChangesAsync(ct);
        return Result<Cliente>.Success(ToEntity(row));
    }
    private static Cliente ToEntity(Models.Cliente row) => new()
    {
        Id = row.Id,
        Codigo = row.Codigo,
        CUIT = row.CUIT,
        RazonSocial = row.RazonSocial,
        CategoriaIVAId = row.CategoriaIVAId,
        FechaNacimiento = row.FechaNacimiento,
        Activo = row.Activo,
        CreateUserId = row.CreateUserId,
        CreatedDateUtc = row.CreatedDateUtc,
        UpdatedUserId = row.UpdatedUserId ?? 0,
        UpdatedDateUtc = row.UpdatedDateUtc ?? default
    };
}
