namespace BizCuentasCorrientes.QueryResults;

/// <summary>Cliente que se puede elegir como titular en el alta de una cuenta corriente.</summary>
public sealed record ClienteSinCuenta(int Id, string Codigo, string RazonSocial, string CUIT);
