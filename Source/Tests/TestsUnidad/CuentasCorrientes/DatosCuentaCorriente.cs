using BizCuentasCorrientes.QueryResults;

namespace TestsUnidad.CuentasCorrientes;

/// <summary>Datos de ejemplo para los tests de cuenta corriente.</summary>
internal static class DatosCuentaCorriente
{
    public const int UsuarioValido = 7;

    /// <summary>Titular de la cuenta que devuelve Detalle.</summary>
    public const int TitularId = 10;

    public static readonly byte[] VersionVista = [0, 0, 0, 0, 0, 0, 0, 1];

    public static CuentaCorrienteDetalle Detalle(int id, byte[]? version = null, decimal? limite = 1000m, decimal deuda = 0m, bool activo = true) => new(
        Id: id,
        ClienteId: TitularId,
        ClienteCodigo: "C010",
        ClienteRazonSocial: "Cliente de prueba",
        ClienteCUIT: "20-12345678-6",
        MonedaId: 1,
        MonedaCodigo: "ARS",
        MonedaDescripcion: "Peso argentino",
        LimiteCredito: limite,
        Observaciones: null,
        Activo: activo,
        Deuda: deuda,
        RowVersion: version ?? VersionVista);

    public static AutorizadoDetalle Autorizado(int id, int cuentaId, int clienteId, byte[]? version = null) => new(
        Id: id,
        CuentaCorrienteId: cuentaId,
        ClienteId: clienteId,
        ClienteCodigo: "C020",
        ClienteRazonSocial: "Autorizado de prueba",
        ClienteCUIT: "20-22222222-2",
        Observaciones: null,
        Activo: true,
        Deuda: 0m,
        RowVersion: version ?? VersionVista);
}
