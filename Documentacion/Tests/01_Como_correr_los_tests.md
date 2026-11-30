# Cómo correr los tests

Hay tres formas. Las tres corren exactamente los mismos tests: usá la que te quede más cómoda.

## 1. Doble clic (la más simple)

Doble clic en **`CorrerTests.cmd`**, en la carpeta `MIGASOFT_API\Source\Tests`. Corre todo y al final dice si está bien
o no. La ventana queda abierta hasta que apretes una tecla.

También se puede usar desde una consola, parado en `MIGASOFT_API\Source\Tests`, para correr una parte:

| Comando | Qué corre | Tarda |
|---|---|---|
| `CorrerTests` | Todo | ~15 s |
| `CorrerTests unidad` | Solo reglas y casos de uso (no usa la base) | ~2 s |
| `CorrerTests arquitectura` | Solo las reglas de arquitectura (no usa la base) | ~3 s |
| `CorrerTests integracion` | Solo los que le pegan a la API con la base | ~10 s |
| `CorrerTests Cliente` | Solo los tests cuyo nombre contiene "Cliente" | depende |

> La primera vez, o cuando cambia un script de `DataBase/Tablas`, tarda unos segundos más: arma la base `MIGASOFT_Tests`.

## 2. Visual Studio

1. Abrí la solución `Source/MIGASOFT_API/MIGASOFT_API.slnx`.
2. Menú **Prueba → Explorador de pruebas**.
3. Botón **Ejecutar todas**, o clic derecho sobre un test o una carpeta → **Ejecutar**.

Los tests aparecen agrupados por proyecto (`TestsUnidad`, `TestsIntegracion`, `TestsArquitectura`) y por tema.

**Ver qué hizo un test.** Hacé clic en un test y mirá el panel **Resumen de detalles** (abajo o a la derecha).

| Querés ver | Dónde |
|---|---|
| Qué le mandó a la API y qué le volvió | En los tests de integración, **Salida estándar** del panel (si no aparece, el link **Abrir salida adicional**). Cada pedido queda así, aunque el test pase: `>>> POST MIGASOFT/envases`, el JSON enviado, `<<< 201 Created  Location: …` y el JSON recibido. |
| Por qué falló | El mensaje del panel muestra lo esperado, lo recibido y la respuesta de la API; la pila de llamadas tiene links a la línea exacta. |
| El código del test | Doble clic sobre el test. |
| Paso a paso por dentro de la API | Breakpoint (`F9`) en el test, el controller o el caso de uso → clic derecho en el test → **Depurar**. `F10` avanza una línea, `F11` entra al método. |

## 3. Línea de comandos

```powershell
dotnet test --solution Source/MIGASOFT_API/MIGASOFT_API.slnx                       # todos
dotnet test --project Source/Tests/TestsUnidad/TestsUnidad.csproj                   # un proyecto
dotnet test --project Source/Tests/TestsIntegracion/TestsIntegracion.csproj --filter-class "*BajaClienteTests"
dotnet test --project Source/Tests/TestsIntegracion/TestsIntegracion.csproj --filter-method "*Si_adeuda_envases_devuelve_422"
```

## Cómo leer el resultado

| Ves | Significa |
|---|---|
| `correcto [+N/x0/?0]` | N tests pasaron, 0 fallaron, 0 omitidos |
| `con errores NombreDelTest` | Ese test falló; debajo dice qué esperaba y qué recibió |
| `[409] {"isSuccess":false,...}` | Lo que respondió la API en ese test: status y cuerpo |

El nombre del test es una frase que explica la regla, por ejemplo
`Segunda_cuenta_del_cliente_en_la_misma_moneda_devuelve_409`. Si falla, ya sabés qué regla se rompió.

## Si algo sale en rojo

| Mensaje | Causa | Qué hacer |
|---|---|---|
| `Falta la connection string de tests` | No hay connection string configurada | Configurá los user-secrets de ApiWeb como para correr la API |
| Error de conexión a SQL Server | El servidor está apagado | Prendé SQL Server y volvé a correr |
| `no termina en '_Tests'` | La connection string de tests apunta a una base que no es de tests | Es una protección: los tests borran datos. Usá una base que termine en `_Tests` |
| `Falló el script X.sql al armar la base de tests` | Un script de `DataBase/Tablas` tiene un error | Corregí el script; es el mismo que se aplica a la base real |
| `El contrato de la API cambió` | Cambió un request, un DTO o una ruta | Ver [Contrato de la API](03_Como_estan_armados.md#contrato-de-la-api) |
| Cualquier otro test en rojo | Un cambio rompió una regla que antes andaba | Leé el nombre del test y el mensaje: dicen qué regla y qué respondió la API |

Un test en rojo **no se borra ni se "arregla" para que pase**: o se corrige el código, o (si la regla cambió a
propósito) se actualiza el test para la regla nueva.
