namespace BizArticulos.QueryResults;

/// <summary>Un Id que no existe o está dado de baja. Campo es cómo se lo nombra en el mensaje ("la unidad de medida").</summary>
public sealed record ReferenciaInexistente(string Campo, string Id);
