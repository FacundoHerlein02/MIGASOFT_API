namespace BizEnvases.QueryResults;

/// <summary>Un Id que no existe o está dado de baja. Campo es cómo se lo nombra en el mensaje ("el envase").</summary>
public sealed record ReferenciaInexistente(string Campo, int Id);
