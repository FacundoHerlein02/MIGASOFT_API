namespace BizEnvases.Commands;

/// <summary>Entrada del alta de un envase. UserId es quien lo crea: queda en la auditoría.</summary>
public sealed record AltaEnvaseCommand(int UserId, string Codigo, string Descripcion);
