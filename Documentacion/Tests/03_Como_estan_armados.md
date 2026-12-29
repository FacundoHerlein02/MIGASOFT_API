# Cómo están armados los tests

Guía para quien programa en la API, sea persona o agente. **Regla general: todo cambio de comportamiento viaja con su
test.** Si agregás o cambiás una regla, un endpoint o un contrato, el test se agrega o se actualiza en el mismo cambio.

## Qué test escribir

| Cambiaste… | Test | Dónde |
|---|---|---|
| Una regla pura (`Biz<Área>/Domain`) | Unidad | `TestsUnidad/<Área>/Reglas…Tests.cs` |
| Una rama de un caso de uso (validación, error, orden de escritura) | Unidad, con NSubstitute | `TestsUnidad/<Área>/<CasoDeUso>Tests.cs` |
| Un endpoint, un repositorio, una validación de FluentValidation o un script SQL | Integración | `TestsIntegracion/<Área>/…Tests.cs` |
| Un request, un DTO o una ruta | Foto del contrato | Aprobar la foto nueva (ver [abajo](#contrato-de-la-api)) |
| Un módulo `Biz<Área>` o `DC<Área>` nuevo | Arquitectura | `ProjectReference` en `TestsArquitectura.csproj` |

## Estructura

```
Source/Tests/
  Directory.Build.props        xUnit + Shouldly para todos; salida en bin/Tests/<Proyecto>/
  TestsArquitectura/           reglas de dependencias (reflexión) y de tipos (ArchUnitNET)
  TestsUnidad/
    Core/                      Result, Notificacion, Cuit
    Clientes/ CuentasCorrientes/ Envases/
  TestsIntegracion/
    Infraestructura/           base de tests, API en memoria, clase base y helpers
    Clientes/ CuentasCorrientes/ Envases/
    Contrato/                  foto del swagger.json (ContratoApi.aprobado.json)
```

## Base de integración

| Tema | Cómo funciona |
|---|---|
| Nombre | `MIGASOFT_Tests`, en el mismo SQL Server de desarrollo |
| Connection string | `ConnectionStrings:Tests` (user-secrets de ApiWeb o variable `ConnectionStrings__Tests`). Si no está, la `DefaultConnection` con la base `<base>_Tests` |
| Protección | Solo acepta bases que terminen en `_Tests`, y antes del primer test verifica que la API apunte a esa base |
| Esquema | Sale de `DataBase/Tablas/*.sql`, en el orden de sus `FOREIGN KEY`. Se recrea sola cuando un script cambia (guarda una huella) |
| Limpieza | Respawn borra los datos antes de **cada** test, menos las tablas que los scripts cargan con semillas (Moneda, CategoriaIVA, Provincia, TipoDireccion…) |
| Catálogos | `Catalogos.SembrarAsync` carga en cada test una localidad y una sucursal, y busca los ids de lo que ya viene sembrado (monedas, categoría de IVA, tipos) |
| Paralelismo | Apagado: todos comparten la base |

## Escribir un test de integración

Heredá de `PruebaIntegracion` (o de la base del área: `PruebaCliente`, `PruebaCuentaCorriente`, `PruebaEnvase`) y
seguí la forma **preparar → actuar → comprobar**:

```csharp
public class BajaClienteTests(ApiFixture api) : PruebaCliente(api)
{
    [Fact]
    public async Task Si_adeuda_envases_devuelve_422()
    {
        // Preparar: por la API cuando se puede; por SQL solo lo que la API no expone.
        var id = await CrearClienteAsync("C01", "2310101010");
        await Api.EjecutarSqlAsync("INSERT ClienteEnvaseSaldo(...) VALUES (...)", Ct);

        // Actuar + comprobar status y códigos de error exactos.
        (await BorrarAsync(id, version)).Debe(HttpStatusCode.UnprocessableEntity, "CLI_ADEUDA_ENVASES");

        // Comprobar lo que quedó guardado, no solo la respuesta.
        (await ClientesGuardadosAsync()).ShouldBe(1);
    }
}
```

| Herramienta | Para qué |
|---|---|
| `Api.GetAsync / PostAsync / PutAsync / DeleteAsync` | Pedidos a la API. Devuelven `RespuestaApi`. Sin `token`, van con el token por defecto (ver abajo); con `ApiFixture.SinToken`, anónimos |
| `Api.EmitirTokenAsync(usuarioId, Ct)` | Abre una sesión y firma un token para ese usuario sin pasar por el login (lento a propósito) |
| `respuesta.Debe(status, códigos…)` | Exige status y códigos; si falla, muestra el cuerpo de la respuesta |
| `respuesta.Data`, `.Id`, `.RowVersion`, `.Codigos` | Lectura rápida del `ApiResponse` |
| `Api.EjecutarSqlAsync` / `Api.EscalarAsync<T>` | Preparar datos y verificar lo guardado |
| `Ct` | El `CancellationToken` del test: pasalo siempre |

Reglas:

- Todo endpoint exige token. En los tests opera el **usuario 2** (`PruebaIntegracion.Operador`), con todos los
  permisos menos `USUARIOS_ADMINISTRAR`: así no cuenta como administrador. Los tests de `Seguridad` (`PruebaSeguridad`)
  operan como `ADMIN.TESTS`, un administrador que se crea en el primer pedido que lo necesita. Para probar con otro
  usuario, pasá su token (`TokenDeAsync(id)` en `PruebaSeguridad`); para un pedido anónimo, `ApiFixture.SinToken`.
- Cada test arranca con la base vacía: **no dependas de otro test**.
- Las tablas con semilla (`Moneda`, `CategoriaIVA`, `TipoDireccion`, `Provincia`…) **no** se limpian entre tests. Si un test
  modifica una, la restaura en un `finally` (ver `DatosBorradosClienteTests`): si no, rompe a todos los que vienen después.
- Nada de `NOCHECK CONSTRAINT`: si hace falta un dato, armalo completo y respetando las FK (ver `AgregarDeudaAsync`).
- El nombre del test es la regla en una frase: `Entregar_mas_que_el_stock_devuelve_422_y_no_registra_nada`.
- Un test que se pone en rojo por un bug **no se adapta al bug**: se corrige el código o se reporta.

## Escribir un test de unidad

Los puertos se reemplazan con `Substitute.For<IPuerto>()`. Para el `IUnitOfWork`, el doble ejecuta la operación tal
cual, así se ve qué corre adentro de la transacción (ver `DeleteClienteUseCaseTests`). Comprobá también **qué no se
llamó**: `_repositorio.ReceivedCalls().ShouldBeEmpty()` demuestra que un error cortó antes de escribir.

## Contrato de la API

`Contrato/ContratoApiTests` compara el `swagger.json` contra `Contrato/ContratoApi.aprobado.json`.

| Situación | Qué hacer |
|---|---|
| El test falla y **no** querías cambiar el contrato | Volvé atrás el cambio: romperías la UI |
| El test falla y el cambio **es** a propósito | Revisá `ContratoApi.recibido.json`, reemplazá con él el `.aprobado.json` y avisá a la UI qué cambió |

El `.recibido.json` no se versiona (está en `.gitignore`); el `.aprobado.json` sí.

## Comandos

Ver [Cómo correr los tests](01_Como_correr_los_tests.md).
