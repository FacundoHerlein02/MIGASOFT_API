namespace BizClientes.QueryResults;

/// <summary>Id pedido que no existe en su tabla. El caso de uso lo traduce a un error del catálogo.</summary>
public sealed record ReferenciaInexistente(string Campo, int Id);
