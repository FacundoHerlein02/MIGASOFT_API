using BizClientes.Domain;
using BizClientes.Entities;
using BizClientes.QueryResults;

namespace TestsUnidad.Clientes;

/// <summary>Datos de ejemplo para los tests de clientes. Cada llamada devuelve objetos nuevos: las reglas los modifican.</summary>
internal static class DatosCliente
{
    public const int UsuarioValido = 7;
    public const int TipoMail = 1;
    public const int TipoTelefono = 2;

    public static readonly byte[] VersionVista = [0, 0, 0, 0, 0, 0, 0, 1];

    public static IReadOnlyDictionary<int, TipoContactoFormato> TiposContacto { get; } = new Dictionary<int, TipoContactoFormato>
    {
        [TipoMail] = new(TipoMail, "Mail", FormatoContacto.Email),
        [TipoTelefono] = new(TipoTelefono, "Teléfono", FormatoContacto.Telefono)
    };

    public static Cliente Cliente(int id = 0) => new()
    {
        Id = id,
        Codigo = " C01 ",
        CUIT = "20-12345678-6",
        RazonSocial = "Cliente de prueba",
        CategoriaIVAId = 1,
        RowVersion = id > 0 ? VersionVista : []
    };

    public static ClienteDireccion Direccion(int id = 0, bool principal = false) => new()
    {
        Id = id,
        TipoDireccionId = 1,
        Calle = "Calle",
        Numero = "123",
        CodigoPostal = "1000",
        LocalidadId = 1,
        EsPrincipal = principal
    };

    public static ClienteContacto Contacto(int tipo, string valor, bool principal = false, int id = 0) => new()
    {
        Id = id,
        TipoContactoId = tipo,
        Valor = valor,
        EsPrincipal = principal
    };
}
