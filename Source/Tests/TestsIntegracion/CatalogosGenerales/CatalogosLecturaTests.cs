using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CatalogosGenerales;

/// <summary>Catálogos de solo lectura: lo que siembran los scripts, sin lo inactivo ni lo dado de baja.</summary>
public class CatalogosLecturaTests(ApiFixture api) : PruebaIntegracion(api)
{
    private async Task<JsonElement[]> ListarAsync(string recurso) =>
        [.. (await Api.GetAsync($"MIGASOFT/{recurso}", Ct)).Debe(HttpStatusCode.OK).Data.EnumerateArray()];

    private static string?[] Textos(JsonElement[] filas, string campo) => [.. filas.Select(f => f.GetProperty(campo).GetString())];

    [Fact]
    public async Task Monedas_trae_las_sembradas_por_codigo_sin_inactivas_ni_dadas_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT Moneda(Codigo, Descripcion, Activo, CreateUserId) VALUES ('AAA', 'Inactiva', 0, {Usuario});
            INSERT Moneda(Codigo, Descripcion, Activo, CreateUserId, IsDeleted) VALUES ('BBB', 'De baja', 1, {Usuario}, 1);
            """,
            "DELETE Moneda WHERE Codigo IN ('AAA', 'BBB');",
            async () =>
            {
                var monedas = await ListarAsync("monedas");

                Textos(monedas, "codigo").ShouldBe(["ARS", "USD"]);
                Textos(monedas, "descripcion").ShouldBe(["Peso argentino", "Dólar estadounidense"]);
                monedas.Select(m => m.GetProperty("id").GetInt32()).ShouldBe([Catalogos.PesosId, Catalogos.DolaresId]);
            });

    [Fact]
    public async Task Categorias_de_IVA_trae_las_sembradas_por_descripcion_sin_las_dadas_de_baja() =>
        await ConFilasTemporalesAsync(
            $"INSERT CategoriaIVA(Codigo, Descripcion, CodigoArca, LetraFactura, CreateUserId, IsDeleted) VALUES ('ZZ', 'De baja', 99, 'B', {Usuario}, 1);",
            "DELETE CategoriaIVA WHERE Codigo = 'ZZ';",
            async () =>
            {
                var categorias = await ListarAsync("categorias-iva");

                Textos(categorias, "descripcion").ShouldBe(["Cliente del Exterior", "Consumidor Final", "Exento", "IVA Liberado Ley 19.640",
                    "IVA No Alcanzado", "Monotributista Social", "Monotributo", "Monotributo Trabajador Independiente Promovido",
                    "No Categorizado", "Proveedor del Exterior", "Responsable Inscripto"]);
                Textos(categorias, "codigo").ShouldBe(["CE", "CF", "EX", "IL", "NA", "MS", "MO", "MP", "NC", "PE", "RI"]);
                Textos(categorias, "letraFactura").ShouldBe(["B", "B", "B", "B", "B", "A", "A", "A", "B", "B", "A"]);
                categorias[10].GetProperty("id").GetInt32().ShouldBe(Catalogos.CategoriaIvaId);
            });

    [Fact]
    public async Task Provincias_trae_las_24_por_nombre_sin_inactivas_ni_dadas_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT Provincia(Codigo, Nombre, Activo, CreateUserId) VALUES ('98', 'Aaa inactiva', 0, {Usuario});
            INSERT Provincia(Codigo, Nombre, Activo, CreateUserId, IsDeleted) VALUES ('99', 'Aaa de baja', 1, {Usuario}, 1);
            """,
            "DELETE Provincia WHERE Codigo IN ('98', '99');",
            async () =>
            {
                var provincias = await ListarAsync("provincias");

                provincias.Length.ShouldBe(24);
                Textos(provincias, "nombre")[..3].ShouldBe(["Buenos Aires", "Catamarca", "Chaco"]);
                provincias[0].GetProperty("id").GetInt32()
                    .ShouldBe(await Api.EscalarAsync<int>("SELECT Id FROM Provincia WHERE Codigo = '01'", Ct));
            });

    [Fact]
    public async Task Tipos_de_direccion_trae_los_sembrados_por_descripcion_sin_inactivos_ni_dados_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT TipoDireccion(Descripcion, Activo, CreateUserId) VALUES ('Aaa inactivo', 0, {Usuario});
            INSERT TipoDireccion(Descripcion, CreateUserId, IsDeleted) VALUES ('Aaa de baja', {Usuario}, 1);
            """,
            "DELETE TipoDireccion WHERE Descripcion LIKE 'Aaa %';",
            async () => Textos(await ListarAsync("tipos-direccion"), "descripcion")
                .ShouldBe(["Deposito", "Domicilio Comercial", "Domicilio de Entrega", "Domicilio Fiscal"]));

    [Fact]
    public async Task Tipos_de_contacto_trae_los_sembrados_con_su_formato_sin_inactivos_ni_dados_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT TipoContacto(Descripcion, Formato, Activo, CreateUserId) VALUES ('Aaa inactivo', 'TEXTO', 0, {Usuario});
            INSERT TipoContacto(Descripcion, Formato, CreateUserId, IsDeleted) VALUES ('Aaa de baja', 'TEXTO', {Usuario}, 1);
            """,
            "DELETE TipoContacto WHERE Descripcion LIKE 'Aaa %';",
            async () =>
            {
                var tipos = await ListarAsync("tipos-contacto");

                Textos(tipos, "descripcion").ShouldBe(["Celular", "Email", "Telefono Fijo", "Web", "WhatsApp"]);
                Textos(tipos, "formato").ShouldBe(["TELEFONO", "EMAIL", "TELEFONO", "WEB", "TELEFONO"]);
            });

    /// <summary>El motivo de la etapa: antes estos ids solo se conseguían mirando la base.</summary>
    [Fact]
    public async Task Con_los_ids_que_devuelve_la_API_alcanza_para_dar_de_alta_un_cliente_con_cuenta_corriente()
    {
        var categoria = (await ListarAsync("categorias-iva")).Single(c => c.GetProperty("codigo").GetString() == "RI");
        var moneda = (await ListarAsync("monedas")).Single(m => m.GetProperty("codigo").GetString() == "ARS");
        var tipoDireccion = (await ListarAsync("tipos-direccion"))[0];
        var tipoContacto = (await ListarAsync("tipos-contacto")).Single(t => t.GetProperty("formato").GetString() == "EMAIL");
        var provincia = (await ListarAsync("provincias")).Single(p => p.GetProperty("nombre").GetString() == "Cordoba");
        var localidadId = (await Api.PostAsync("MIGASOFT/localidades",
            new { provinciaId = provincia.GetProperty("id").GetInt32(), nombre = "Villa María" }, Ct)).Debe(HttpStatusCode.Created).Id;

        (await Api.PostAsync("MIGASOFT/clientes", new
        {
            codigo = "C01",
            cuit = Cuit.Valido("2310101010"),
            razonSocial = "Cliente C01",
            categoriaIVAId = categoria.GetProperty("id").GetInt32(),
            fechaNacimiento = "1990-05-10",
            direcciones = new[]
            {
                new
                {
                    tipoDireccionId = tipoDireccion.GetProperty("id").GetInt32(), calle = "San Martín", numero = "10",
                    codigoPostal = "5900", localidadId, esPrincipal = true
                }
            },
            contactos = new[] { new { tipoContactoId = tipoContacto.GetProperty("id").GetInt32(), valor = "c01@ejemplo.com", esPrincipal = true } },
            cuentaCorriente = new { monedaId = moneda.GetProperty("id").GetInt32() }
        }, Ct)).Debe(HttpStatusCode.Created);

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteDireccion WHERE LocalidadId = {localidadId}", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE MonedaId = {Catalogos.PesosId}", Ct)).ShouldBe(1);
    }
}
