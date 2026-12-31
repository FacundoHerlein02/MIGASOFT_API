using BizClientes.Domain;
using BizClientes.Entities;
using BizClientes.QueryResults;
using BizCuentasCorrientes.Entities;
using static TestsUnidad.Clientes.DatosCliente;

namespace TestsUnidad.Clientes;

/// <summary>Reglas del detalle de un cliente: direcciones, contactos y pertenencia de las filas.</summary>
public class ReglasClienteTests
{
    [Fact]
    public void Sin_direcciones_devuelve_direccion_requerida() =>
        ReglasCliente.PrepararDetalle([], [], TiposContacto).Errors.Select(e => e.Code).ShouldBe(["CLI_DIRECCION_REQUERIDA"]);

    [Fact]
    public void Si_no_marcaron_direccion_principal_la_primera_pasa_a_serlo()
    {
        List<ClienteDireccion> direcciones = [Direccion(), Direccion()];

        ReglasCliente.PrepararDetalle(direcciones, [], TiposContacto).IsSuccess.ShouldBeTrue();

        direcciones.Select(d => d.EsPrincipal).ShouldBe([true, false]);
    }

    [Fact]
    public void Si_marcaron_una_direccion_principal_se_respeta()
    {
        List<ClienteDireccion> direcciones = [Direccion(), Direccion(principal: true)];

        ReglasCliente.PrepararDetalle(direcciones, [], TiposContacto).IsSuccess.ShouldBeTrue();

        direcciones.Select(d => d.EsPrincipal).ShouldBe([false, true]);
    }

    [Fact]
    public void Contactos_quedan_con_una_principal_por_tipo_y_el_valor_normalizado()
    {
        List<ClienteContacto> contactos =
        [
            Contacto(TipoMail, "A@Mail.com"),
            Contacto(TipoMail, "b@mail.com"),
            Contacto(TipoTelefono, "011 4555-1234"),
            Contacto(TipoTelefono, "011 4555-9999", principal: true)
        ];

        ReglasCliente.PrepararDetalle([Direccion()], contactos, TiposContacto).IsSuccess.ShouldBeTrue();

        contactos.Select(c => c.EsPrincipal).ShouldBe([true, false, false, true]);
        contactos.Select(c => c.ValorNormalizado).ShouldBe(["a@mail.com", "b@mail.com", "01145551234", "01145559999"]);
    }

    [Fact]
    public void Acumula_todos_los_errores_y_no_modifica_nada()
    {
        List<ClienteDireccion> direcciones = [Direccion(principal: true), Direccion(principal: true)];
        List<ClienteContacto> contactos =
        [
            Contacto(TipoMail, "a@mail.com", principal: true),
            Contacto(TipoMail, "b@mail.com", principal: true),
            Contacto(TipoTelefono, "sin numeros"),
            Contacto(tipo: 99, "x")
        ];

        var resultado = ReglasCliente.PrepararDetalle(direcciones, contactos, TiposContacto);

        resultado.Errors.Select(e => e.Code).ShouldBe([
            "CLI_DIRECCION_PRINCIPAL_DUPLICADA",
            "CLI_CONTACTO_PRINCIPAL_DUPLICADO",
            "CLI_REFERENCIA_INEXISTENTE",
            "CLI_CONTACTO_INVALIDO"]);
        // Si algo falla no se normaliza nada: el comando queda como vino.
        contactos.ShouldAllBe(c => c.ValorNormalizado == null);
    }

    [Fact]
    public void Pertenencia_acepta_ids_propios_y_filas_nuevas_sin_id()
    {
        var actual = Detalle();

        ReglasCliente.ValidarPertenencia(actual, [10, 0], [20], [30]).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Pertenencia_rechaza_ids_ajenos_y_repetidos()
    {
        var resultado = ReglasCliente.ValidarPertenencia(Detalle(), [10, 10], [99], [98]);

        resultado.Errors.Select(e => e.Code).ShouldBe(["CLI_FILA_INVALIDA", "CLI_FILA_INVALIDA", "CLI_FILA_INVALIDA"]);
    }

    private static ClienteDetalle Detalle() => new(
        Cliente(id: 1),
        [Direccion(id: 10)],
        [Contacto(TipoMail, "a@mail.com", id: 20)],
        [new ClienteCuentaCorriente { Id = 30 }]);

    [Theory]
    [InlineData("CF", false, false, new string[0])]
    [InlineData(null, false, false, new string[0])]
    [InlineData("RI", false, false, new[] { "CLI_CONSUMIDOR_FINAL_CATEGORIA" })]
    [InlineData("CF", true, false, new[] { "CLI_CONSUMIDOR_FINAL_CON_CUENTA" })]
    [InlineData("EX", true, true, new[] { "CLI_CONSUMIDOR_FINAL_EN_USO", "CLI_CONSUMIDOR_FINAL_CATEGORIA", "CLI_CONSUMIDOR_FINAL_CON_CUENTA" })]
    public void El_consumidor_final_es_uno_solo_de_su_categoria_y_sin_cuenta(string? categoria, bool conCuenta, bool hayOtro, string[] errores) =>
        ReglasCliente.ValidarConsumidorFinal(categoria, conCuenta, hayOtro).Errors.Select(e => e.Code).ShouldBe(errores);
}
