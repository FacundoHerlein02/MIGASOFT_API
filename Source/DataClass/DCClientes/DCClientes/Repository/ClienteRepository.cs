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

public class ClienteRepository : IGenericBrowseRepository<Cliente>, IClienteRepository
{
    private const string IndiceUnicoCuit = "UX_Cliente_CUIT";
    private const string IndiceUnicoCodigo = "UX_Cliente_Codigo";
    private const string IndiceUnicoConsumidorFinal = "UX_Cliente_EsConsumidorFinal";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    public ClienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    } 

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
            EsConsumidorFinal = cliente.EsConsumidorFinal,
            FechaNacimiento = cliente.FechaNacimiento,
            Observaciones = cliente.Observaciones,
            Activo = cliente.Activo,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc,
            ClienteDireccion = [.. direcciones.Select(d => NuevaDireccion(d, userId, ahoraUtc))],
            ClienteContacto = [.. contactos.Select(c => NuevoContacto(c, userId, ahoraUtc))]
        };

        _dbContext.Cliente.Add(model);

        if (await GuardarAsync(ct) is { } error)
            return Result<Cliente>.Failure(error);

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
                EsConsumidorFinal = c.EsConsumidorFinal,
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
                Activo = cc.Activo,
                RowVersion = cc.RowVersion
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

        if (sql.Message.Contains(IndiceUnicoConsumidorFinal))
            return Errors.Clientes.ConsumidorFinalEnUso;

        return null;
    }

    public async Task<IEnumerable<Cliente>> BrowseAsync(string text, int limit,CancellationToken ct)
    {
        return await _dbContext.Cliente        
            .Where(c => !c.IsDeleted && (c.RazonSocial.Contains(text) || c.CUIT.Contains(text)))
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
   
    public Task<bool> ExisteAsync(int clienteId, CancellationToken ct) =>
    _dbContext.Cliente.AnyAsync(c => c.Id == clienteId && !c.IsDeleted, ct);

    /// <summary>
    /// Sincroniza el agregado con el estado final en dos SaveChanges (dentro de la transacción del caso de uso):
    /// 1) datos del cliente (acá se chequea el RowVersion), desmarca todas las principales y da de baja las filas
    ///    que no volvieron; 2) modifica las filas con Id e inserta las nuevas, ya con sus principales finales.
    /// Son dos pasos porque SQL valida los índices UX_*_Principal sentencia por sentencia: cambiar la principal
    /// de A a B en un solo paso puede marcar B antes de desmarcar A.
    /// </summary>
    public async Task<Result> UpdateAsync(
        int userId,
        Cliente cliente,
        IReadOnlyList<ClienteDireccion> direcciones,
        IReadOnlyList<ClienteContacto> contactos,
        CancellationToken ct)
    {
        var ahoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var row = await _dbContext.Cliente
            .Include(c => c.ClienteDireccion.Where(d => !d.IsDeleted))
            .Include(c => c.ClienteContacto.Where(x => !x.IsDeleted))
            .FirstOrDefaultAsync(c => c.Id == cliente.Id && !c.IsDeleted, ct);

        if (row is null)
            return Result.Failure(Errors.Clientes.NoEncontrado);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio la UI.
        _dbContext.Entry(row).Property(c => c.RowVersion).OriginalValue = cliente.RowVersion;

        // Paso 1. La auditoría cambia siempre: así el UPDATE del cliente sale siempre y chequea la versión.
        row.Codigo = cliente.Codigo;
        row.CUIT = cliente.CUIT;
        row.RazonSocial = cliente.RazonSocial;
        row.NombreFantasia = cliente.NombreFantasia;
        row.CategoriaIVAId = cliente.CategoriaIVAId;
        row.EsConsumidorFinal = cliente.EsConsumidorFinal;
        row.FechaNacimiento = cliente.FechaNacimiento;
        row.Observaciones = cliente.Observaciones;
        row.Activo = cliente.Activo;
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = ahoraUtc;

        var direccionesQueVuelven = direcciones.Where(d => d.Id > 0).Select(d => d.Id).ToHashSet();
        foreach (var existente in row.ClienteDireccion)
        {
            existente.EsPrincipal = false;
            if (!direccionesQueVuelven.Contains(existente.Id))
            {
                existente.IsDeleted = true;
                existente.DeletedUserId = userId;
                existente.DeletedDateUtc = ahoraUtc;
            }
        }

        var contactosQueVuelven = contactos.Where(c => c.Id > 0).Select(c => c.Id).ToHashSet();
        foreach (var existente in row.ClienteContacto)
        {
            existente.EsPrincipal = false;
            if (!contactosQueVuelven.Contains(existente.Id))
            {
                existente.IsDeleted = true;
                existente.DeletedUserId = userId;
                existente.DeletedDateUtc = ahoraUtc;
            }
        }

        if (await GuardarAsync(ct) is { } errorPaso1)
            return Result.Failure(errorPaso1);

        // Paso 2. La pertenencia de cada Id ya la validó el caso de uso, y el RowVersion garantiza que no cambió.
        var direccionesActuales = row.ClienteDireccion.Where(d => !d.IsDeleted).ToDictionary(d => d.Id);
        foreach (var direccion in direcciones)
        {
            if (direccion.Id > 0)
            {
                var existente = direccionesActuales[direccion.Id];
                CopiarDireccion(direccion, existente);

                // Auditoría solo si algo cambió de verdad.
                if (_dbContext.Entry(existente).State == EntityState.Modified)
                {
                    existente.UpdatedUserId = userId;
                    existente.UpdatedDateUtc = ahoraUtc;
                }
            }
            else
            {
                row.ClienteDireccion.Add(NuevaDireccion(direccion, userId, ahoraUtc));
            }
        }

        var contactosActuales = row.ClienteContacto.Where(c => !c.IsDeleted).ToDictionary(c => c.Id);
        foreach (var contacto in contactos)
        {
            if (contacto.Id > 0)
            {
                var existente = contactosActuales[contacto.Id];
                CopiarContacto(contacto, existente);

                if (_dbContext.Entry(existente).State == EntityState.Modified)
                {
                    existente.UpdatedUserId = userId;
                    existente.UpdatedDateUtc = ahoraUtc;
                }
            }
            else
            {
                row.ClienteContacto.Add(NuevoContacto(contacto, userId, ahoraUtc));
            }
        }

        if (await GuardarAsync(ct) is { } errorPaso2)
            return Result.Failure(errorPaso2);

        return Result.Success();
    }

    /// <summary>
    /// Baja lógica con ExecuteUpdate (sin cargar filas). ExecuteUpdate NO chequea el token de concurrencia:
    /// la versión va a mano en el Where, y 0 filas afectadas significa que otro usuario lo modificó.
    /// </summary>
    public async Task<Result> SoftDeleteAsync(int userId, int clienteId, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var filas = await _dbContext.Cliente
            .Where(c => c.Id == clienteId && !c.IsDeleted && c.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.IsDeleted, true)
                .SetProperty(c => c.DeletedUserId, userId)
                .SetProperty(c => c.DeletedDateUtc, ahoraUtc), ct);

        if (filas == 0)
            return Result.Failure(Errors.Generales.RegistroModificado);

        await _dbContext.ClienteDireccion
            .Where(d => d.ClienteId == clienteId && !d.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.IsDeleted, true)
                .SetProperty(d => d.DeletedUserId, userId)
                .SetProperty(d => d.DeletedDateUtc, ahoraUtc), ct);

        await _dbContext.ClienteContacto
            .Where(c => c.ClienteId == clienteId && !c.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.IsDeleted, true)
                .SetProperty(c => c.DeletedUserId, userId)
                .SetProperty(c => c.DeletedDateUtc, ahoraUtc), ct);

        return Result.Success();
    }

    // Traduce a errores del catálogo los fallos esperables al guardar. Lo demás sigue como excepción (500).
    private async Task<AppError?> GuardarAsync(CancellationToken ct)
    {
        try
        {
            await _dbContext.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Va primero: hereda de DbUpdateException.
            return Errors.Generales.RegistroModificado;
        }
        catch (DbUpdateException ex) when (ErrorPorIndiceUnico(ex) is { } error)
        {
            return error;
        }
    }

    // Filas nuevas para el alta y la modificación: los datos salen de Copiar*, la auditoría de alta va acá.
    private static Models.ClienteDireccion NuevaDireccion(ClienteDireccion origen, int userId, DateTime ahoraUtc)
    {
        var nueva = new Models.ClienteDireccion { CreateUserId = userId, CreatedDateUtc = ahoraUtc };
        CopiarDireccion(origen, nueva);
        return nueva;
    }

    private static Models.ClienteContacto NuevoContacto(ClienteContacto origen, int userId, DateTime ahoraUtc)
    {
        var nuevo = new Models.ClienteContacto { CreateUserId = userId, CreatedDateUtc = ahoraUtc };
        CopiarContacto(origen, nuevo);
        return nuevo;
    }

    private static void CopiarDireccion(ClienteDireccion origen, Models.ClienteDireccion destino)
    {
        destino.TipoDireccionId = origen.TipoDireccionId;
        destino.Calle = origen.Calle;
        destino.Numero = origen.Numero;
        destino.Piso = origen.Piso;
        destino.Depto = origen.Depto;
        destino.Torre = origen.Torre;
        destino.Sector = origen.Sector;
        destino.Manzana = origen.Manzana;
        destino.CodigoPostal = origen.CodigoPostal;
        destino.LocalidadId = origen.LocalidadId;
        destino.Observaciones = origen.Observaciones;
        destino.EsPrincipal = origen.EsPrincipal;
    }

    private static void CopiarContacto(ClienteContacto origen, Models.ClienteContacto destino)
    {
        destino.TipoContactoId = origen.TipoContactoId;
        destino.Valor = origen.Valor;
        destino.ValorNormalizado = origen.ValorNormalizado;
        destino.EsPrincipal = origen.EsPrincipal;
    }
}
