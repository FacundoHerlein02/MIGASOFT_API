namespace BizClientes.Interfaces;

/// <summary>Hechos que impiden dar de baja a un cliente. Qué error corresponde lo decide el caso de uso.</summary>
public interface IRestriccionesBajaCliente
{
    /// <summary>true si tiene envases prestados sin devolver.</summary>
    Task<bool> TieneEnvasesAdeudadosAsync(int clienteId, CancellationToken ct);

    /// <summary>
    /// true si alguna cuota de un comprobante no anulado tiene saldo sin imputar, contando lo que compró el cliente
    /// y lo que compraron los autorizados en sus cuentas (el titular responde por ellos).
    /// </summary>
    Task<bool> TieneDeudaPendienteAsync(int clienteId, CancellationToken ct);
}
