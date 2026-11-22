namespace BizEnvases.Domain;

/// <summary>Cambio neto a aplicar en los envases que adeuda un cliente.</summary>
public sealed record DeltaSaldo(int ClienteId, int EnvaseId, int Delta);
