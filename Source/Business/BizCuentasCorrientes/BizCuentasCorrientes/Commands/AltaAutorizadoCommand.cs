namespace BizCuentasCorrientes.Commands;

/// <summary>Autoriza a un cliente ya registrado a comprar con la cuenta corriente de otro (el titular).</summary>
public sealed record AltaAutorizadoCommand(
    int UserId,
    int CuentaId,
    int ClienteId,
    string? Observaciones);
